namespace SLopti;

using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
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

        BuildNav();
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
            ("Калькулятор рейда", "raid", () => new RaidCalcPage(this)),
            ("Генетика", "genetics", () => new GeneticsPage(this)),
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

        // Анимация запуска: прозрачность 0→1 (260ms) + масштаб 0.96→1.0
        RootLayout.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(260)) { EasingFunction = ease });
        RootScale.BeginAnimation(ScaleTransform.ScaleXProperty, new DoubleAnimation(0.96, 1.0, TimeSpan.FromMilliseconds(260)) { EasingFunction = ease });
        RootScale.BeginAnimation(ScaleTransform.ScaleYProperty, new DoubleAnimation(0.96, 1.0, TimeSpan.FromMilliseconds(260)) { EasingFunction = ease });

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
        NativeMethods.RegisterHotKey(helper.Handle, HotkeyOverlay, NativeMethods.MOD_NOREPEAT, NativeMethods.VK_F8);
        NativeMethods.RegisterHotKey(helper.Handle, HotkeyRestore, NativeMethods.MOD_CONTROL | NativeMethods.MOD_ALT | NativeMethods.MOD_NOREPEAT, NativeMethods.VK_F7);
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
        SetStatus(ok ? $"Ctrl+Alt+F7: возвращено нативное разрешение {w}×{h}." : "Не удалось вернуть разрешение: " + msg);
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
