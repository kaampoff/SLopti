using System.Windows;

namespace SLopti.Setup;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        bool silent = e.Args.Any(a =>
            string.Equals(a, "--update", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(a, "--silent", StringComparison.OrdinalIgnoreCase));

        if (silent)
        {
            ShutdownMode = ShutdownMode.OnExplicitShutdown;
            int code = SilentUpdater.Run();
            Shutdown(code);
            return;
        }

        var w = new MainWindow();
        MainWindow = w;
        w.Show();
    }
}
