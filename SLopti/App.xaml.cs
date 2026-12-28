using System.Windows;
using System.Windows.Threading;
using SLopti.Core;

namespace SLopti;

public partial class App : Application
{
    public AppSettings Settings { get; private set; }

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        if (e.Args.Any(a => string.Equals(a, "--uninstall", StringComparison.OrdinalIgnoreCase)))
        {
            ShutdownMode = ShutdownMode.OnExplicitShutdown;
            Uninstaller.Run();
            Shutdown();
            return;
        }

        ShutdownMode = ShutdownMode.OnExplicitShutdown;
        Settings = SettingsStore.Load();
        ThemeManager.Init(Resources, Settings.Theme);

        if (string.IsNullOrEmpty(Settings.RustPath))
        {
            try { Settings.RustPath = Services.SteamService.FindRustPath() ?? ""; } catch { }
        }

        // Экран запуска с анимацией логотипа
        var splash = new SplashWindow();
        splash.Show();

        // Даём экрану запуска отрисоваться и проиграть анимацию
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        await Task.Delay(1050);

        var w = new MainWindow();
        MainWindow = w;
        ShutdownMode = ShutdownMode.OnMainWindowClose;
        w.Show();
        splash.CloseAnimated();
    }
}
