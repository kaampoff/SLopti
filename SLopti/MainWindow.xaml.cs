namespace SLopti;

using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;
using SLopti.Core;
using SLopti.Pages;
using SLopti.Services;

public partial class MainWindow : Window
{
    public AppSettings Settings { get; }
    public bool StretchedActive { get; set; }
    public int StretchedHz { get; set; }
    public CrosshairPage Crosshair { get; private set; }

    private sealed class NavItem
    {
        public string Title = "";
        public Border Container;
        public TextBlock Label;
        public Path IconPath;
        public PageBase Page;
    }

    private readonly List<NavItem> _nav = new();
    private Border _indicator;
    private TranslateTransform _indicatorShift;
    private PageBase _current;
    private bool _firstSelect = true;
    private bool _themeReady;
    private Action<string> _keyCaptureCallback;
    private Action _keyCaptureCancel;
    private Action<int, int> _hotkeyCapture;
    private Action _hotkeyCaptureCancel;
    private ReleaseInfo _pendingRelease;
    private bool _updateBusy;

    private readonly DispatcherTimer _rustTimer;
    private bool _rustWasRunning;
    private HwndSource _hwndSource;
    private const int HotkeyOverlay = 0x5101;
    private const int HotkeyRestore = 0x5102;
    private const double NavItemHeight = 36;
    private const double NavItemGap = 2;

    public MainWindow()
    {
        Settings = ((App)Application.Current).Settings;
        InitializeComponent();
        try { Icon = BitmapFrame.Create(new Uri("pack://application:,,,/Resources/SLopti.ico")); } catch { }

        TitleVersionText.Text = "v" + AppInfo.Version;
        StatusVersionText.Text = $"SLopti v{AppInfo.Version} · kaampoff · EAC Safe";

        BuildNav();
        BuildWebTools();
        BuildThemeCombo();

        AdminStatusText.Text = AdminHelper.IsAdmin ? "ADMIN" : "USER";
        ThemeManager.ThemeChanged += OnThemeChanged;
        OnThemeChanged();

        _rustTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2) };
        _rustTimer.Tick += RustTimer_Tick;
        _rustTimer.Start();

        Loaded += MainWindow_Loaded;
        Closing += MainWindow_Closing;
        PreviewKeyDown += MainWindow_PreviewKeyDown;
        PreviewMouseDown += MainWindow_PreviewMouseDown;
    }

    // ================= Захват клавиш для PvP-биндов =================
    public void BeginKeyCapture(Action<string> onCaptured, Action onCancel = null)
    {
        _keyCaptureCallback = onCaptured;
        _keyCaptureCancel = onCancel;
        SetStatus("Нажмите клавишу или кнопку мыши для назначения бинда. Esc - отмена.");
    }

    public void CancelKeyCapture()
    {
        var cancel = _keyCaptureCancel;
        _keyCaptureCallback = null;
        _keyCaptureCancel = null;
        cancel?.Invoke();
        SetStatus("Назначение клавиши отменено.");
    }

    private void MainWindow_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (_hotkeyCapture != null)
        {
            e.Handled = true;
            var hkKey = e.Key == Key.System ? e.SystemKey : e.Key;
            if (hkKey == Key.Escape) { CancelHotkeyCapture(); return; }
            if (IsModifierKey(hkKey)) return;
            if (hkKey is Key.ImeProcessed or Key.DeadCharProcessed) return;

            int mods = 0;
            var km = Keyboard.Modifiers;
            if (km.HasFlag(ModifierKeys.Alt)) mods |= 1;
            if (km.HasFlag(ModifierKeys.Control)) mods |= 2;
            if (km.HasFlag(ModifierKeys.Shift)) mods |= 4;
            if (km.HasFlag(ModifierKeys.Windows)) mods |= 8;

            int vk = KeyInterop.VirtualKeyFromKey(hkKey);
            if (vk <= 0) return;

            bool isFunctionKey = hkKey >= Key.F1 && hkKey <= Key.F12;
            if (mods == 0 && !isFunctionKey)
            {
                SetStatus("Нужен модификатор (Ctrl, Alt, Shift) или клавиша F1-F12.");
                return;
            }

            var hotkeyCb = _hotkeyCapture;
            _hotkeyCapture = null;
            _hotkeyCaptureCancel = null;
            hotkeyCb(mods, vk);
            return;
        }

        if (_keyCaptureCallback == null) return;
        e.Handled = true;
        if (e.Key == Key.Escape) { CancelKeyCapture(); return; }
        if (e.Key is Key.System or Key.ImeProcessed or Key.DeadCharProcessed) return;
        var mapped = KeyNameMapper.MapKey(e.Key);
        if (mapped == null) return;
        var cb = _keyCaptureCallback;
        _keyCaptureCallback = null;
        _keyCaptureCancel = null;
        cb(mapped);
    }

    private static bool IsModifierKey(Key key) => key is Key.LeftCtrl or Key.RightCtrl or Key.LeftAlt or Key.RightAlt
        or Key.LeftShift or Key.RightShift or Key.LWin or Key.RWin or Key.System or Key.None or Key.Apps or Key.CapsLock;

    // ================= Настройка глобальных горячих клавиш =================
    public void BeginHotkeyCapture(Action<int, int> onCaptured, Action onCancel = null)
    {
        CancelKeyCapture();
        _hotkeyCapture = onCaptured;
        _hotkeyCaptureCancel = onCancel;
        SetStatus("Нажмите новую комбинацию клавиш (например, Ctrl+Alt+F9). Esc - отмена.");
    }

    public void CancelHotkeyCapture()
    {
        var cancel = _hotkeyCaptureCancel;
        _hotkeyCapture = null;
        _hotkeyCaptureCancel = null;
        cancel?.Invoke();
        SetStatus("Назначение горячей клавиши отменено.");
    }

    public string OverlayHotkeyText => HotkeyText(Settings.HotkeyOverlayMods, Settings.HotkeyOverlayKey);
    public string RestoreHotkeyText => HotkeyText(Settings.HotkeyRestoreMods, Settings.HotkeyRestoreKey);

    public static string HotkeyText(int mods, int vk)
    {
        var parts = new List<string>();
        if ((mods & 2) != 0) parts.Add("Ctrl");
        if ((mods & 1) != 0) parts.Add("Alt");
        if ((mods & 4) != 0) parts.Add("Shift");
        if ((mods & 8) != 0) parts.Add("Win");
        parts.Add(KeyDisplayName(vk));
        return string.Join("+", parts);
    }

    private static string KeyDisplayName(int vk)
    {
        var key = KeyInterop.KeyFromVirtualKey(vk);
        if (key >= Key.A && key <= Key.Z) return key.ToString();
        if (key >= Key.D0 && key <= Key.D9) return ((int)(key - Key.D0)).ToString();
        if (key >= Key.NumPad0 && key <= Key.NumPad9) return "Num" + ((int)(key - Key.NumPad0));
        if (key >= Key.F1 && key <= Key.F24) return "F" + ((int)key - (int)Key.F1 + 1);
        return key switch
        {
            Key.Space => "Space",
            Key.Tab => "Tab",
            Key.Insert => "Insert",
            Key.Delete => "Delete",
            Key.Home => "Home",
            Key.End => "End",
            Key.PageUp => "PageUp",
            Key.PageDown => "PageDown",
            Key.OemTilde => "~",
            Key.OemMinus => "-",
            Key.OemPlus => "=",
            Key.OemOpenBrackets => "[",
            Key.OemCloseBrackets => "]",
            Key.OemPipe => "\\",
            Key.OemSemicolon => ";",
            Key.OemQuotes => "'",
            Key.OemComma => ",",
            Key.OemPeriod => ".",
            Key.OemQuestion => "/",
            _ => key.ToString()
        };
    }

    /// <summary>Назначает новую глобальную горячую клавишу (overlay = прицел, иначе возврат разрешения).</summary>
    public bool TrySetHotkey(bool overlay, int mods, int vk)
    {
        string label = HotkeyText(mods, vk);
        int otherMods = overlay ? Settings.HotkeyRestoreMods : Settings.HotkeyOverlayMods;
        int otherVk = overlay ? Settings.HotkeyRestoreKey : Settings.HotkeyOverlayKey;
        if (otherMods == mods && otherVk == vk)
        {
            SetStatus($"Комбинация {label} уже назначена на другую функцию.");
            return false;
        }

        int oldMods = overlay ? Settings.HotkeyOverlayMods : Settings.HotkeyRestoreMods;
        int oldVk = overlay ? Settings.HotkeyOverlayKey : Settings.HotkeyRestoreKey;
        int id = overlay ? HotkeyOverlay : HotkeyRestore;
        IntPtr hwnd = new WindowInteropHelper(this).Handle;

        if (hwnd != IntPtr.Zero)
        {
            NativeMethods.UnregisterHotKey(hwnd, id);
            if (!NativeMethods.RegisterHotKey(hwnd, id, (uint)(mods | (int)NativeMethods.MOD_NOREPEAT), (uint)vk))
            {
                NativeMethods.RegisterHotKey(hwnd, id, (uint)(oldMods | (int)NativeMethods.MOD_NOREPEAT), (uint)oldVk);
                SetStatus($"Не удалось назначить {label}: комбинация занята другой программой.");
                return false;
            }
        }

        if (overlay)
        {
            Settings.HotkeyOverlayMods = mods;
            Settings.HotkeyOverlayKey = vk;
        }
        else
        {
            Settings.HotkeyRestoreMods = mods;
            Settings.HotkeyRestoreKey = vk;
        }
        SaveSettings();
        SetStatus($"Горячая клавиша изменена: {label}");
        return true;
    }

    private void MainWindow_PreviewMouseDown(object sender, MouseButtonEventArgs e)
    {
        if (_keyCaptureCallback == null) return;
        e.Handled = true;
        var mapped = KeyNameMapper.MapMouse(e.ChangedButton);
        if (mapped == null) return;
        var cb = _keyCaptureCallback;
        _keyCaptureCallback = null;
        _keyCaptureCancel = null;
        cb(mapped);
    }

    // ================= Навигация =================
    private void BuildNav()
    {
        var defs = new (string title, string icon, Func<PageBase> factory)[]
        {
            ("Диагностика системы", "diagnostics", () => new DiagnosticsPage(this)),
            ("Конфигуратор Rust", "config", () => new RustConfigPage(this)),
            ("PvP-бинды", "keyboard", () => new PvpBindsPage(this)),
            ("Растяг экрана", "stretch", () => new StretchedResPage(this)),
            ("Прицел", "crosshair", () => { Crosshair = new CrosshairPage(this); return Crosshair; }),
            ("Коды камер", "camera", () => new CctvPage(this)),
            ("Система и Сеть", "tweaks", () => new SystemTweaksPage(this)),
            ("Очистка и Steam", "cleanup", () => new CleanupSteamPage(this)),
        };

        _indicatorShift = new TranslateTransform(0, 0);
        _indicator = new Border
        {
            Width = 2,
            Height = 18,
            CornerRadius = new CornerRadius(1),
            RenderTransform = _indicatorShift,
            VerticalAlignment = VerticalAlignment.Top,
            HorizontalAlignment = HorizontalAlignment.Left
        };
        _indicator.SetResourceReference(Border.BackgroundProperty, "Brush.Accent");
        IndicatorCanvas.Children.Add(_indicator);

        foreach (var def in defs)
        {
            var page = def.factory();
            var container = new Border
            {
                Height = NavItemHeight,
                CornerRadius = new CornerRadius(4),
                Margin = new Thickness(0, 0, 0, NavItemGap),
                Cursor = Cursors.Hand,
                Background = Brushes.Transparent
            };
            var inner = new Grid { Background = Brushes.Transparent };
            var iconVb = IconFactory.Make(def.icon, 16, "Brush.Muted");
            iconVb.HorizontalAlignment = HorizontalAlignment.Left;
            iconVb.Margin = new Thickness(14, 0, 0, 0);
            iconVb.VerticalAlignment = VerticalAlignment.Center;
            inner.Children.Add(iconVb);
            var iconPath = (Path)iconVb.Child;
            var label = Ui.Text(def.title, 12.5, "Brush.Muted");
            label.Margin = new Thickness(42, 0, 0, 0);
            label.VerticalAlignment = VerticalAlignment.Center;
            inner.Children.Add(label);
            container.Child = inner;

            var item = new NavItem { Title = def.title, Container = container, Label = label, IconPath = iconPath, Page = page };
            int idx = _nav.Count;
            container.MouseLeftButtonUp += (_, _) => SelectTab(idx);
            container.MouseEnter += (_, _) => { if (_current != page) container.SetResourceReference(Border.BackgroundProperty, "Brush.Hover"); };
            container.MouseLeave += (_, _) => { if (_current != page) container.SetResourceReference(Border.BackgroundProperty, "Brush.Transparent"); };
            _nav.Add(item);
            NavPanel.Children.Add(container);
        }
    }

    // ================= Веб-инструменты =================
    private void BuildWebTools()
    {
        WebToolsPanel.Children.Add(MakeWebToolButton("Калькулятор рейда", AppInfo.WebRaidCalculatorUrl,
            "Открыт калькулятор рейда RustExplore в браузере"));
        WebToolsPanel.Children.Add(MakeWebToolButton("Калькулятор генетики", AppInfo.WebGeneticsCalculatorUrl,
            "Открыт калькулятор скрещивания Rust Breeder в браузере"));
    }

    private Button MakeWebToolButton(string title, string url, string statusText)
    {
        var btn = new Button
        {
            Style = Ui.SysStyle("Btn.Secondary"),
            Height = 32,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            Margin = new Thickness(0, 0, 0, 6),
            ToolTip = url
        };
        var sp = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        var icon = IconFactory.Make("external", 14, "Brush.Accent");
        icon.VerticalAlignment = VerticalAlignment.Center;
        sp.Children.Add(icon);
        var label = Ui.Text(title, 12, "Brush.Text");
        label.Margin = new Thickness(8, 0, 0, 0);
        label.VerticalAlignment = VerticalAlignment.Center;
        sp.Children.Add(label);
        btn.Content = sp;
        btn.Click += (_, _) => OpenWebTool(url, statusText);
        return btn;
    }

    private void OpenWebTool(string url, string statusText)
    {
        try
        {
            Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
            SetStatus(statusText);
        }
        catch (Exception ex)
        {
            SetStatus("Не удалось открыть браузер: " + ex.Message);
        }
    }

    private void SelectTab(int index)
    {
        if (index < 0 || index >= _nav.Count) return;
        _current?.OnDeactivated();

        for (int i = 0; i < _nav.Count; i++)
        {
            bool sel = i == index;
            var item = _nav[i];
            item.Label.SetResourceReference(TextBlock.ForegroundProperty, sel ? "Brush.Text" : "Brush.Muted");
            item.Label.FontWeight = sel ? FontWeights.SemiBold : FontWeights.Normal;
            item.IconPath.SetResourceReference(Shape.StrokeProperty, sel ? "Brush.Accent" : "Brush.Muted");
            item.Container.SetResourceReference(Border.BackgroundProperty, sel ? "Brush.AccentSoft" : "Brush.Transparent");
        }

        // Плавное перетекание индикатора (200ms QuinticEase)
        double targetY = index * (NavItemHeight + NavItemGap) + (NavItemHeight - 18) / 2.0;
        if (_firstSelect)
        {
            _indicatorShift.Y = targetY;
            _firstSelect = false;
        }
        else
        {
            var anim = new DoubleAnimation(targetY, TimeSpan.FromMilliseconds(200))
            {
                EasingFunction = new QuinticEase { EasingMode = EasingMode.EaseOut }
            };
            _indicatorShift.BeginAnimation(TranslateTransform.YProperty, anim);
        }

        // Плавный переход контента (Opacity + сдвиг по Y на 8px)
        var page = _nav[index].Page;
        _current = page;
        PageHost.Content = page;
        PageHost.Opacity = 0;
        var tt = new TranslateTransform(0, 8);
        PageHost.RenderTransform = tt;
        var ease = new CubicEase { EasingMode = EasingMode.EaseOut };
        PageHost.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(220)) { EasingFunction = ease });
        tt.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(8, 0, TimeSpan.FromMilliseconds(220)) { EasingFunction = ease });

        page.OnActivated();
        SetStatus($"Раздел: {_nav[index].Title}");
    }

    // ================= Темы =================
    private void BuildThemeCombo()
    {
        foreach (var t in ThemeManager.Themes) ThemeCombo.Items.Add(t.Name);
        int idx = Array.FindIndex(ThemeManager.Themes, t => t.Id == ThemeManager.CurrentId);
        ThemeCombo.SelectedIndex = Math.Max(0, idx);
        ThemeCombo.SelectionChanged += (_, _) =>
        {
            if (!_themeReady) return;
            int i = ThemeCombo.SelectedIndex;
            if (i < 0 || i >= ThemeManager.Themes.Length) return;
            var def = ThemeManager.Themes[i];
            ThemeManager.Apply(def.Id);
            Settings.Theme = def.Id;
            SaveSettings();
            SetStatus($"Тема оформления: {def.Name}");
        };
        _themeReady = true;
    }

    private void OnThemeChanged()
    {
        var def = ThemeManager.Current;
        AccentLabel.Text = def.AccentHex;
        ThemeNameLabel.Text = def.Name;
    }

    // ================= Запуск =================
    private void MainWindow_Loaded(object sender, RoutedEventArgs e)
    {
        var ease = new CubicEase { EasingMode = EasingMode.EaseOut };

        // Анимация запуска: прозрачность 0→1 (380ms) + масштаб 0.93→1.0
        RootLayout.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(380)) { EasingFunction = ease });
        RootScale.BeginAnimation(ScaleTransform.ScaleXProperty, new DoubleAnimation(0.93, 1.0, TimeSpan.FromMilliseconds(380)) { EasingFunction = ease });
        RootScale.BeginAnimation(ScaleTransform.ScaleYProperty, new DoubleAnimation(0.93, 1.0, TimeSpan.FromMilliseconds(380)) { EasingFunction = ease });

        // Микро-анимация отрисовки логотипа: контур щита рисуется, затем проявляется молния
        LogoShield.StrokeDashArray = new DoubleCollection { 400, 400 };
        LogoShield.BeginAnimation(Shape.StrokeDashOffsetProperty, new DoubleAnimation(400, 0, TimeSpan.FromMilliseconds(700))
        {
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
        });
        LogoBolt.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(320))
        {
            BeginTime = TimeSpan.FromMilliseconds(380),
            EasingFunction = ease
        });

        SelectTab(0);
        Crosshair?.RestoreState();

        // Фоновая проверка обновлений через 2 секунды после запуска
        _ = CheckForUpdatesAfterStartupAsync();
    }

    private void MainWindow_Closing(object sender, System.ComponentModel.CancelEventArgs e)
    {
        _rustTimer.Stop();
        Crosshair?.Shutdown();
        if (_hwndSource != null)
        {
            var hwnd = new WindowInteropHelper(this).Handle;
            NativeMethods.UnregisterHotKey(hwnd, HotkeyOverlay);
            NativeMethods.UnregisterHotKey(hwnd, HotkeyRestore);
            _hwndSource.RemoveHook(WndProc);
        }
        ThemeManager.ThemeChanged -= OnThemeChanged;
        SaveSettings();
    }

    // ================= Горячие клавиши =================
    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        var helper = new WindowInteropHelper(this);
        _hwndSource = HwndSource.FromHwnd(helper.Handle);
        _hwndSource?.AddHook(WndProc);
        RegisterHotkeys(helper.Handle);
    }

    private void RegisterHotkeys(IntPtr hwnd)
    {
        if (hwnd == IntPtr.Zero) return;
        if (Settings.HotkeyOverlayKey <= 0) { Settings.HotkeyOverlayMods = 0; Settings.HotkeyOverlayKey = 0x77; }
        if (Settings.HotkeyRestoreKey <= 0) { Settings.HotkeyRestoreMods = 3; Settings.HotkeyRestoreKey = 0x76; }
        NativeMethods.RegisterHotKey(hwnd, HotkeyOverlay, (uint)(Settings.HotkeyOverlayMods | (int)NativeMethods.MOD_NOREPEAT), (uint)Settings.HotkeyOverlayKey);
        NativeMethods.RegisterHotKey(hwnd, HotkeyRestore, (uint)(Settings.HotkeyRestoreMods | (int)NativeMethods.MOD_NOREPEAT), (uint)Settings.HotkeyRestoreKey);
    }

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == NativeMethods.WM_HOTKEY)
        {
            int id = wParam.ToInt32();
            if (id == HotkeyOverlay)
            {
                Crosshair?.ToggleOverlay();
                handled = true;
            }
            else if (id == HotkeyRestore)
            {
                RestoreNativeFromHotkey();
                handled = true;
            }
        }
        return IntPtr.Zero;
    }

    private void RestoreNativeFromHotkey()
    {
        if (string.IsNullOrEmpty(Settings.NativeWidth)) return;
        if (!int.TryParse(Settings.NativeWidth, out int w) || !int.TryParse(Settings.NativeHeight, out int h)) return;
        int.TryParse(Settings.NativeHz, out int hz);
        var mode = DisplayService.FindMode(w, h, hz) ?? new DisplayService.Mode { Index = -1, Width = w, Height = h, Hz = hz };
        var (ok, msg, _) = DisplayService.ApplyMode(mode);
        StretchedActive = false;
        SetStatus(ok ? $"{RestoreHotkeyText}: возвращено нативное разрешение {w}×{h}." : "Не удалось вернуть разрешение: " + msg);
    }

    // ================= Авто-возврат разрешения при закрытии RustClient.exe =================
    private void RustTimer_Tick(object sender, EventArgs e)
    {
        if (!Settings.AutoRestoreOnRustClose || string.IsNullOrEmpty(Settings.NativeWidth)) return;
        bool running = ProcessRunner.IsProcessRunning("RustClient");
        if (running)
        {
            _rustWasRunning = true;
            return;
        }
        if (!_rustWasRunning) return;
        _rustWasRunning = false;

        if (!int.TryParse(Settings.NativeWidth, out int nw) || !int.TryParse(Settings.NativeHeight, out int nh)) return;
        var cur = DisplayService.GetCurrent();
        if (cur.Width == nw && cur.Height == nh) return;

        int.TryParse(Settings.NativeHz, out int nhz);
        var mode = DisplayService.FindMode(nw, nh, nhz) ?? new DisplayService.Mode { Index = -1, Width = nw, Height = nh, Hz = nhz };
        var (ok, _, _) = DisplayService.ApplyMode(mode);
        if (ok)
        {
            StretchedActive = false;
            SetStatus($"RustClient.exe закрыт - автоматически возвращено родное разрешение {nw}×{nh}.");
        }
    }

    // ================= Автообновление =================
    private async Task CheckForUpdatesAfterStartupAsync()
    {
        try
        {
            await Task.Delay(2000);
            await CheckForUpdatesAsync(false);
        }
        catch { }
    }

    private async void UpdateCheckBtn_Click(object sender, RoutedEventArgs e)
    {
        await CheckForUpdatesAsync(true);
    }

    private async Task CheckForUpdatesAsync(bool manual)
    {
        if (_updateBusy) return;
        if (manual) SetStatus("Проверка обновлений...");
        var (release, error) = await UpdateService.GetLatestAsync();
        if (release == null)
        {
            if (manual) SetStatus("Не удалось проверить обновления");
            return;
        }
        if (UpdateService.IsNewer(release))
        {
            _pendingRelease = release;
            ShowUpdateBanner(release);
            SetStatus($"Доступна новая версия SLopti v{release.Version}");
        }
        else if (manual)
        {
            SetStatus("У вас установлена актуальная версия");
        }
    }

    private void ShowUpdateBanner(ReleaseInfo release)
    {
        UpdateTitle.Text = $"Доступна новая версия SLopti v{release.Version}";
        string notes = (release.Notes ?? "").Trim();
        if (notes.Length > 260) notes = notes.Substring(0, 257).TrimEnd() + "...";
        UpdateNotes.Text = string.IsNullOrEmpty(notes)
            ? "Нажмите «Обновить сейчас», чтобы скачать и установить новую версию."
            : notes;
        UpdateProgressPanel.Visibility = Visibility.Collapsed;
        UpdateButtonsPanel.Visibility = Visibility.Visible;
        UpdateNowBtn.IsEnabled = true;
        UpdateLaterBtn.IsEnabled = true;
        UpdateNowBtn.Content = "Обновить сейчас";
        UpdateBanner.Visibility = Visibility.Visible;

        var ease = new CubicEase { EasingMode = EasingMode.EaseOut };
        UpdateBanner.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(240)) { EasingFunction = ease });
        UpdateBannerShift.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(-10, 0, TimeSpan.FromMilliseconds(240)) { EasingFunction = ease });
    }

    private void HideUpdateBanner()
    {
        if (UpdateBanner.Visibility != Visibility.Visible) return;
        var anim = new DoubleAnimation(0, TimeSpan.FromMilliseconds(160));
        anim.Completed += (_, _) =>
        {
            UpdateBanner.Visibility = Visibility.Collapsed;
            UpdateBanner.Opacity = 1;
        };
        UpdateBanner.BeginAnimation(OpacityProperty, anim);
    }

    private void UpdateLaterBtn_Click(object sender, RoutedEventArgs e)
    {
        HideUpdateBanner();
        SetStatus("Обновление отложено");
    }

    private async void UpdateNowBtn_Click(object sender, RoutedEventArgs e)
    {
        await StartUpdateAsync();
    }

    private async Task StartUpdateAsync()
    {
        if (_updateBusy || _pendingRelease == null) return;
        _updateBusy = true;
        UpdateNowBtn.IsEnabled = false;
        UpdateLaterBtn.IsEnabled = false;
        UpdateNowBtn.Content = "Загрузка...";
        UpdateProgressPanel.Visibility = Visibility.Visible;
        UpdateProgressFill.Width = 0;
        UpdateProgressText.Text = "Подготовка загрузки...";
        UpdateProgressText.SetResourceReference(TextBlock.ForegroundProperty, "Brush.Muted");
        SetStatus($"Загрузка обновления SLopti v{_pendingRelease.Version}...");

        try
        {
            string dest = UpdateService.UpdateInstallerPath;
            var progress = new Progress<(long received, long total)>(p => UpdateDownloadProgress(p.received, p.total));
            await UpdateService.DownloadInstallerAsync(_pendingRelease, dest, progress);

            if (!File.Exists(dest) || new FileInfo(dest).Length <= UpdateService.MinInstallerBytes)
            {
                UpdateProgressText.Text = "Скачанный файл повреждён или слишком мал. Попробуйте ещё раз.";
                UpdateProgressText.SetResourceReference(TextBlock.ForegroundProperty, "Brush.Danger");
                UpdateNowBtn.IsEnabled = true;
                UpdateLaterBtn.IsEnabled = true;
                UpdateNowBtn.Content = "Обновить сейчас";
                SetStatus("Не удалось скачать обновление");
                _updateBusy = false;
                return;
            }

            UpdateProgressText.Text = "Загрузка завершена. Запуск установщика...";
            UpdateProgressText.SetResourceReference(TextBlock.ForegroundProperty, "Brush.Success");
            _updateBusy = false;

            Process.Start(new ProcessStartInfo(dest, "--update") { UseShellExecute = true });
            Application.Current.Shutdown();
        }
        catch (Exception ex)
        {
            UpdateProgressText.Text = "Не удалось скачать обновление: " + ex.Message;
            UpdateProgressText.SetResourceReference(TextBlock.ForegroundProperty, "Brush.Danger");
            UpdateNowBtn.IsEnabled = true;
            UpdateLaterBtn.IsEnabled = true;
            UpdateNowBtn.Content = "Обновить сейчас";
            SetStatus("Не удалось скачать обновление");
            _updateBusy = false;
        }
    }

    private void UpdateDownloadProgress(long received, long total)
    {
        double mbReceived = received / 1024.0 / 1024.0;
        if (total > 0)
        {
            double mbTotal = total / 1024.0 / 1024.0;
            int pct = (int)Math.Clamp(received * 100.0 / total, 0, 100);
            UpdateProgressText.Text = $"Загрузка: {mbReceived:0.0} МБ из {mbTotal:0.0} МБ ({pct}%)";
            double width = UpdateProgressTrack.ActualWidth;
            if (width > 0) UpdateProgressFill.Width = Math.Max(2, width * pct / 100.0);
        }
        else
        {
            UpdateProgressText.Text = $"Загрузка: {mbReceived:0.0} МБ";
        }
    }

    // ================= Общие методы =================
    public void SaveSettings()
    {
        SettingsStore.Save(Settings);
    }

    public void SetStatus(string text)
    {
        StatusText.Text = text ?? "";
    }

    public void ShowInfoDialog(string title, string text)
    {
        MessageBox.Show(this, text, "SLopti - " + title, MessageBoxButton.OK, MessageBoxImage.Information);
    }

    // ================= Кнопки окна =================
    private void AboutBtn_Click(object sender, RoutedEventArgs e) => ShowAbout();

    private void MinBtn_Click(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;

    private void MaxBtn_Click(object sender, RoutedEventArgs e)
    {
        WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
        if (WindowState == WindowState.Maximized) RootBorder.Padding = new Thickness(7);
        else RootBorder.Padding = new Thickness(0);
    }

    private void CloseBtn_Click(object sender, RoutedEventArgs e) => Close();

    protected override void OnStateChanged(EventArgs e)
    {
        base.OnStateChanged(e);
        RootBorder.Padding = WindowState == WindowState.Maximized ? new Thickness(7) : new Thickness(0);
    }

    // ================= О программе =================
    private void ShowAbout()
    {
        var w = new Window
        {
            Width = 440,
            SizeToContent = SizeToContent.Height,
            WindowStyle = WindowStyle.None,
            AllowsTransparency = true,
            Background = Brushes.Transparent,
            ResizeMode = ResizeMode.NoResize,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            Owner = this,
            ShowInTaskbar = false,
            Title = "О программе SLopti"
        };

        var root = new Border
        {
            CornerRadius = new CornerRadius(8),
            BorderThickness = new Thickness(1),
            Padding = new Thickness(22),
        };
        root.SetResourceReference(Border.BackgroundProperty, "Brush.Bg");
        root.SetResourceReference(Border.BorderBrushProperty, "Brush.BorderStrong");
        w.Content = root;

        var sp = new StackPanel();

        var head = new StackPanel { Orientation = Orientation.Horizontal };
        var logo = IconFactory.Make("logo", 30, "Brush.Accent");
        logo.Margin = new Thickness(0, 0, 12, 0);
        head.Children.Add(logo);
        var titleStack = new StackPanel();
        titleStack.Children.Add(Ui.Text("SLopti", 18, "Brush.Text", FontWeights.SemiBold));
        titleStack.Children.Add(Ui.Mono("v" + AppInfo.Version + " · EAC Safe", 11.5, "Brush.Muted"));
        head.Children.Add(titleStack);
        sp.Children.Add(head);

        var desc = Ui.Sub("Безопасный оптимизатор и PvP/PvE-инструментарий для Rust. Не читает и не изменяет память RustClient.exe, не трогает файлы игры (кроме пользовательских конфигов cfg) и не автоматизирует стрельбу.");
        desc.Margin = new Thickness(0, 14, 0, 0);
        sp.Children.Add(desc);

        var info = Ui.Mono("Автор и издатель: kaampoff\nЛицензия: MIT\nСборка: .NET 8 · WPF · win-x64", 12, "Brush.Muted");
        info.Margin = new Thickness(0, 12, 0, 0);
        info.TextWrapping = TextWrapping.Wrap;
        sp.Children.Add(info);

        var links = new WrapPanel { Margin = new Thickness(0, 14, 0, 0) };
        var repoBtn = Ui.Btn("GitHub", (_, _) => OpenUrl(AppInfo.RepoUrl), "Btn.Secondary", "folder");
        repoBtn.Margin = new Thickness(0, 0, 8, 6);
        var siteBtn = Ui.Btn("Промо-сайт", (_, _) => OpenUrl(AppInfo.SiteUrl), "Btn.Secondary", "info");
        siteBtn.Margin = new Thickness(0, 0, 8, 6);
        var closeBtn = Ui.Btn("Закрыть", (_, _) => w.Close(), "Btn.Primary", "check");
        closeBtn.Margin = new Thickness(0, 0, 8, 6);
        links.Children.Add(repoBtn);
        links.Children.Add(siteBtn);
        links.Children.Add(closeBtn);
        sp.Children.Add(links);

        sp.Children.Add(Ui.Text("© kaampoff · 2026", 11, "Brush.Dim"));
        root.Child = sp;

        root.MouseLeftButtonDown += (_, me) => { if (me.ButtonState == MouseButtonState.Pressed) w.DragMove(); };
        w.ShowDialog();
    }

    private static void OpenUrl(string url)
    {
        try { Process.Start(new ProcessStartInfo(url) { UseShellExecute = true }); } catch { }
    }
}
