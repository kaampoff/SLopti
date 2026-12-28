using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using Microsoft.Win32;
using ShapePath = System.Windows.Shapes.Path;

namespace SLopti.Setup;

public class MainWindow : Window
{
    private static string Version => SetupInfo.Version;
    private const string Publisher = "kaampoff";

    private static readonly (string Id, string Name)[] Themes =
    {
        ("ObsidianRust", "Obsidian Rust"),
        ("PureOLED", "Pure OLED"),
        ("CarbonEmerald", "Carbon Emerald"),
        ("MidnightCobalt", "Midnight Cobalt"),
        ("StealthAmber", "Stealth Amber"),
        ("MonochromeSlate", "Monochrome Slate")
    };

    private TextBox _pathBox;
    private ComboBox _themeCombo;
    private CheckBox _desktopCheck;
    private CheckBox _runCheck;
    private Border _progressFill;
    private Border _progressTrack;
    private TextBlock _statusText;
    private Button _installButton;
    private Button _browseButton;
    private bool _installed;
    private bool _busy;

    public MainWindow()
    {
        Width = 560;
        Height = 380;
        WindowStyle = WindowStyle.None;
        AllowsTransparency = true;
        Background = Brushes.Transparent;
        ResizeMode = ResizeMode.NoResize;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        Title = "SLopti Setup";
        try { Icon = BitmapFrame.Create(new Uri("pack://application:,,,/Resources/SLopti.ico")); } catch { }
        FontFamily = (FontFamily)FindResource("Font.UI");
        UseLayoutRounding = true;
        SnapsToDevicePixels = true;
        TextOptions.SetTextFormattingMode(this, TextFormattingMode.Display);
        BuildUi();
        Loaded += OnLoaded;
    }

    // ---------- Ресурсы ----------
    private Brush Res(string key) => (Brush)FindResource(key);
    private Style St(string key) => (Style)FindResource(key);

    private TextBlock Txt(string text, double size, string brushKey = "Brush.Text", FontWeight? weight = null, bool wrap = false, bool mono = false)
    {
        var tb = new TextBlock
        {
            Text = text,
            FontSize = size,
            FontFamily = (FontFamily)FindResource(mono ? "Font.Mono" : "Font.UI"),
            Foreground = Res(brushKey),
            TextWrapping = wrap ? TextWrapping.Wrap : TextWrapping.NoWrap,
            VerticalAlignment = VerticalAlignment.Center
        };
        if (weight.HasValue) tb.FontWeight = weight.Value;
        if (mono)
        {
            Typography.SetNumeralAlignment(tb, FontNumeralAlignment.Tabular);
        }
        return tb;
    }

    private static Viewbox MakeIcon(string name, double size, Brush stroke)
    {
        var geo = Geometry.Parse(name);
        var path = new ShapePath
        {
            Data = geo,
            Stroke = stroke,
            StrokeThickness = 1.5,
            StrokeStartLineCap = PenLineCap.Round,
            StrokeEndLineCap = PenLineCap.Round,
            StrokeLineJoin = PenLineJoin.Round,
            Fill = null
        };
        return new Viewbox { Width = size, Height = size, Child = path, Stretch = Stretch.Uniform };
    }

    // ---------- Построение интерфейса ----------
    private void BuildUi()
    {
        var rootBorder = new Border
        {
            CornerRadius = new CornerRadius(10),
            Background = Res("Brush.Bg"),
            BorderBrush = Res("Brush.Border"),
            BorderThickness = new Thickness(1),
            ClipToBounds = true
        };
        Content = rootBorder;

        var layout = new Grid { Opacity = 0 };
        var scale = new ScaleTransform(0.96, 0.96);
        layout.RenderTransform = scale;
        layout.RenderTransformOrigin = new Point(0.5, 0.5);
        rootBorder.Child = layout;

        var grid = new Grid();
        grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(40) });
        grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        layout.Children.Add(grid);

        // ---- Заголовок окна ----
        var titleBar = new Grid { Background = Brushes.Transparent };
        titleBar.MouseLeftButtonDown += (_, e) => { if (e.ButtonState == MouseButtonState.Pressed) DragMove(); };
        titleBar.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        titleBar.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        titleBar.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        titleBar.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        titleBar.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var logo = MakeIcon("M12 2 L20 5 V11 C20 16 16.5 19.5 12 22 C7.5 19.5 4 16 4 11 V5 Z", 16, Res("Brush.Accent"));
        logo.Margin = new Thickness(16, 0, 8, 0);
        logo.VerticalAlignment = VerticalAlignment.Center;
        logo.Name = "LogoMark";
        Grid.SetColumn(logo, 0);
        titleBar.Children.Add(logo);

        var titleText = Txt("SLopti Setup", 12.5, "Brush.Text", FontWeights.SemiBold);
        Grid.SetColumn(titleText, 1);
        titleBar.Children.Add(titleText);

        var closeBtn = new Button { Style = St("Btn.Ghost"), Content = MakeIcon("M6 6 L18 18 M18 6 L6 18", 14, Res("Brush.Muted")), ToolTip = "Закрыть" };
        closeBtn.Click += (_, _) => Close();
        Grid.SetColumn(closeBtn, 4);
        titleBar.Children.Add(closeBtn);

        Grid.SetRow(titleBar, 0);
        grid.Children.Add(titleBar);

        // ---- Контент ----
        var content = new StackPanel { Margin = new Thickness(22, 4, 22, 18) };
        Grid.SetRow(content, 1);
        grid.Children.Add(content);

        // Шапка
        var header = new Grid { Margin = new Thickness(0, 0, 0, 14) };
        var headerLeft = new StackPanel();
        headerLeft.Children.Add(Txt("Установка SLopti", 19, "Brush.Text", FontWeights.SemiBold));
        var sub = Txt("Безопасный оптимизатор Rust · EAC Safe · издатель " + Publisher, 12, "Brush.Muted");
        sub.Margin = new Thickness(0, 3, 0, 0);
        headerLeft.Children.Add(sub);
        header.Children.Add(headerLeft);

        var badge = new Border
        {
            Background = Res("Brush.AccentSoft"),
            CornerRadius = new CornerRadius(4),
            Padding = new Thickness(8, 3, 8, 3),
            HorizontalAlignment = HorizontalAlignment.Right,
            VerticalAlignment = VerticalAlignment.Top,
            Child = Txt("v" + Version, 11, "Brush.Accent", FontWeights.SemiBold, mono: true)
        };
        header.Children.Add(badge);
        content.Children.Add(header);

        // Путь установки
        content.Children.Add(Txt("Папка установки", 11.5, "Brush.Muted"));
        var pathRow = new Grid { Margin = new Thickness(0, 5, 0, 10) };
        pathRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        pathRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        _pathBox = new TextBox
        {
            Style = St("Input.Text"),
            Text = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "SLopti"),
            FontFamily = (FontFamily)FindResource("Font.Mono"),
            FontSize = 11.5
        };
        Grid.SetColumn(_pathBox, 0);
        pathRow.Children.Add(_pathBox);
        _browseButton = new Button { Style = St("Btn.Secondary"), Content = "Обзор…", Margin = new Thickness(8, 0, 0, 0), Width = 84 };
        _browseButton.Click += OnBrowse;
        Grid.SetColumn(_browseButton, 1);
        pathRow.Children.Add(_browseButton);
        content.Children.Add(pathRow);

        // Тема
        content.Children.Add(Txt("Тема оформления по умолчанию", 11.5, "Brush.Muted"));
        _themeCombo = new ComboBox { Style = St("Input.Combo"), Margin = new Thickness(0, 5, 0, 10) };
        foreach (var t in Themes) _themeCombo.Items.Add(t.Name);
        _themeCombo.SelectedIndex = 0;
        content.Children.Add(_themeCombo);

        // Чекбоксы
        _desktopCheck = new CheckBox { Style = St("Check.Dark") };
        _desktopCheck.Content = TxtRow("Создать ярлык на рабочем столе", null);
        _desktopCheck.IsChecked = true;
        _desktopCheck.Margin = new Thickness(0, 0, 0, 7);
        content.Children.Add(_desktopCheck);

        _runCheck = new CheckBox { Style = St("Check.Dark") };
        _runCheck.Content = TxtRow("Запустить SLopti после установки", null);
        _runCheck.IsChecked = true;
        content.Children.Add(_runCheck);

        // Прогресс
        var progressBlock = new StackPanel { Margin = new Thickness(0, 12, 0, 10) };
        _progressTrack = new Border
        {
            Height = 6,
            CornerRadius = new CornerRadius(3),
            Background = Res("Brush.Border"),
            ClipToBounds = true
        };
        _progressFill = new Border
        {
            Height = 6,
            Width = 0,
            CornerRadius = new CornerRadius(3),
            Background = Res("Brush.Accent"),
            HorizontalAlignment = HorizontalAlignment.Left
        };
        _progressTrack.Child = _progressFill;
        _progressTrack.SizeChanged += (_, _) => { };
        progressBlock.Children.Add(_progressTrack);
        _statusText = Txt("Нажмите «Установить SLopti», чтобы начать.", 11.5, "Brush.Muted");
        _statusText.Margin = new Thickness(0, 7, 0, 0);
        progressBlock.Children.Add(_statusText);
        content.Children.Add(progressBlock);

        // Кнопка установки
        _installButton = new Button { Style = St("Btn.Primary"), Height = 36, Content = "Установить SLopti" };
        _installButton.Click += OnInstallClick;
        content.Children.Add(_installButton);
    }

    private StackPanel TxtRow(string text, string brushKey)
    {
        var sp = new StackPanel { Orientation = Orientation.Horizontal };
        sp.Children.Add(Txt(text, 12.5, brushKey ?? "Brush.Text"));
        return sp;
    }

    // ---------- Анимация запуска ----------
    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        var layout = (Grid)((Border)Content).Child;
        var ease = new CubicEase { EasingMode = EasingMode.EaseOut };

        var fade = new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(260)) { EasingFunction = ease };
        layout.BeginAnimation(OpacityProperty, fade);

        var scale = (ScaleTransform)layout.RenderTransform;
        var sx = new DoubleAnimation(0.96, 1.0, TimeSpan.FromMilliseconds(260)) { EasingFunction = ease };
        var sy = new DoubleAnimation(0.96, 1.0, TimeSpan.FromMilliseconds(260)) { EasingFunction = ease };
        scale.BeginAnimation(ScaleTransform.ScaleXProperty, sx);
        scale.BeginAnimation(ScaleTransform.ScaleYProperty, sy);

        // Микро-анимация отрисовки логотипа
        var logo = FindName("LogoMark") as Viewbox;
        if (logo?.Child is ShapePath p)
        {
            p.StrokeDashArray = new DoubleCollection { 600, 600 };
            var draw = new DoubleAnimation(600, 0, TimeSpan.FromMilliseconds(650))
            {
                BeginTime = TimeSpan.FromMilliseconds(120),
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
            };
            p.BeginAnimation(ShapePath.StrokeDashOffsetProperty, draw);
        }
    }

    // ---------- Обработчики ----------
    private void OnBrowse(object sender, RoutedEventArgs e)
    {
        try
        {
            var dlg = new OpenFolderDialog { Title = "Выберите папку установки SLopti", Multiselect = false };
            var current = _pathBox.Text;
            if (!string.IsNullOrWhiteSpace(current) && Directory.Exists(current)) dlg.InitialDirectory = current;
            if (dlg.ShowDialog() == true && !string.IsNullOrWhiteSpace(dlg.FolderName))
                _pathBox.Text = Path.Combine(dlg.FolderName, "SLopti");
        }
        catch (Exception ex)
        {
            SetStatus("Не удалось открыть диалог: " + ex.Message, "Brush.Danger");
        }
    }

    private async void OnInstallClick(object sender, RoutedEventArgs e)
    {
        if (_busy) return;
        if (_installed)
        {
            Close();
            return;
        }

        string dir = _pathBox.Text?.Trim() ?? "";
        if (string.IsNullOrWhiteSpace(dir) || dir.IndexOfAny(Path.GetInvalidPathChars()) >= 0 || !Path.IsPathRooted(dir))
        {
            SetStatus("Укажите корректный абсолютный путь установки.", "Brush.Danger");
            return;
        }
        if (Process.GetProcessesByName("SLopti").Length > 0)
        {
            SetStatus("SLopti уже запущен. Закройте его и повторите установку.", "Brush.Danger");
            return;
        }

        _busy = true;
        _installButton.IsEnabled = false;
        _browseButton.IsEnabled = false;
        _pathBox.IsEnabled = false;
        _themeCombo.IsEnabled = false;
        _desktopCheck.IsEnabled = false;
        _runCheck.IsEnabled = false;

        try
        {
            string themeId = Themes[Math.Clamp(_themeCombo.SelectedIndex, 0, Themes.Length - 1)].Id;
            bool desktop = _desktopCheck.IsChecked == true;
            bool run = _runCheck.IsChecked == true;

            SetStatus("Распаковка SLopti.exe…", "Brush.Text");
            SetProgress(0.18);
            await Task.Delay(220);

            Directory.CreateDirectory(dir);
            string exePath = Path.Combine(dir, "SLopti.exe");

            using (var res = Assembly.GetExecutingAssembly().GetManifestResourceStream("SLopti.exe"))
            {
                if (res == null) throw new InvalidOperationException("В установщике отсутствует встроенный SLopti.exe.");
                using var fs = File.Create(exePath);
                await res.CopyToAsync(fs);
            }
            await Task.Delay(200);
            SetProgress(0.48);
            SetStatus("Сохранение настроек…", "Brush.Text");
            await Task.Delay(180);
            WriteSettings(themeId, dir);
            SetProgress(0.68);

            SetStatus("Создание ярлыка…", "Brush.Text");
            await Task.Delay(180);
            string shortcutNote = "";
            if (desktop)
            {
                try { CreateDesktopShortcut(exePath, dir); }
                catch (Exception ex) { shortcutNote = " (ярлык не создан: " + ex.Message + ")"; }
            }
            SetProgress(0.84);

            SetStatus("Регистрация в системе…", "Brush.Text");
            await Task.Delay(180);
            RegisterUninstall(exePath, dir);
            SetProgress(1.0);

            await Task.Delay(220);
            _installed = true;
            SetStatus("Установка завершена. SLopti установлен в " + dir + shortcutNote, "Brush.Success");
            _installButton.Content = "Закрыть";
            _installButton.IsEnabled = true;

            if (run && File.Exists(exePath))
            {
                try { Process.Start(new ProcessStartInfo(exePath) { UseShellExecute = true, WorkingDirectory = dir }); Close(); }
                catch { }
            }
        }
        catch (Exception ex)
        {
            SetStatus("Ошибка установки: " + ex.Message, "Brush.Danger");
            _installButton.IsEnabled = true;
            _browseButton.IsEnabled = true;
            _pathBox.IsEnabled = true;
            _themeCombo.IsEnabled = true;
            _desktopCheck.IsEnabled = true;
            _runCheck.IsEnabled = true;
        }
        finally
        {
            _busy = false;
        }
    }

    private void SetStatus(string text, string brushKey)
    {
        _statusText.Text = text;
        _statusText.Foreground = Res(brushKey);
    }

    private void SetProgress(double value)
    {
        double w = _progressTrack.ActualWidth;
        if (w <= 0) w = 514;
        var anim = new DoubleAnimation(_progressFill.Width, w * Math.Clamp(value, 0, 1), TimeSpan.FromMilliseconds(220))
        {
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
        };
        _progressFill.BeginAnimation(WidthProperty, anim);
    }

    private static void WriteSettings(string themeId, string dir)
    {
        var dataDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "SLopti");
        Directory.CreateDirectory(dataDir);
        var file = Path.Combine(dataDir, "settings.json");
        JsonObject root;
        try
        {
            root = File.Exists(file) ? JsonNode.Parse(File.ReadAllText(file)) as JsonObject ?? new JsonObject() : new JsonObject();
        }
        catch
        {
            root = new JsonObject();
        }
        root["Theme"] = themeId;
        root["InstallDir"] = dir;
        File.WriteAllText(file, root.ToJsonString(new JsonSerializerOptions { WriteIndented = true }));
    }

    private static void CreateDesktopShortcut(string exePath, string dir)
    {
        string desktop = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
        string lnk = Path.Combine(desktop, "SLopti.lnk");
        var shellType = Type.GetTypeFromProgID("WScript.Shell");
        if (shellType == null) throw new InvalidOperationException("WScript.Shell недоступен");
        dynamic shell = Activator.CreateInstance(shellType);
        dynamic sc = shell.CreateShortcut(lnk);
        sc.TargetPath = exePath;
        sc.WorkingDirectory = dir;
        sc.IconLocation = exePath + ",0";
        sc.Description = "SLopti - оптимизатор Rust";
        sc.Save();
    }

    private static void RegisterUninstall(string exePath, string dir)
    {
        using var key = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Uninstall\SLopti");
        if (key == null) throw new InvalidOperationException("Не удалось открыть раздел реестра для записи");
        long sizeKb = Math.Max(1, new FileInfo(exePath).Length / 1024);
        key.SetValue("DisplayName", "SLopti");
        key.SetValue("DisplayVersion", Version);
        key.SetValue("Publisher", Publisher);
        key.SetValue("DisplayIcon", exePath + ",0");
        key.SetValue("InstallLocation", dir);
        key.SetValue("UninstallString", $"\"{exePath}\" --uninstall");
        key.SetValue("QuietUninstallString", $"\"{exePath}\" --uninstall");
        key.SetValue("EstimatedSize", (int)sizeKb, RegistryValueKind.DWord);
        key.SetValue("NoModify", 1, RegistryValueKind.DWord);
        key.SetValue("NoRepair", 1, RegistryValueKind.DWord);
        key.SetValue("InstallDate", DateTime.Now.ToString("yyyyMMdd"));
        key.SetValue("URLInfoAbout", "https://github.com/" + Publisher + "/SLopti");
        key.SetValue("HelpLink", "https://github.com/" + Publisher + "/SLopti");
    }
}
