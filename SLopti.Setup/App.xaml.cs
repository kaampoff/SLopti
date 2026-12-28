using System.Windows;

namespace SLopti.Setup;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        var w = new MainWindow();
        MainWindow = w;
        w.Show();
    }
}
