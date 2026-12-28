namespace SLopti.Core;

using System.Diagnostics;
using System.Windows;
using Microsoft.Win32;

/// <summary>Штатное удаление SLopti (вызывается из «Параметры → Приложения» или SLopti.exe --uninstall).</summary>
public static class Uninstaller
{
    public static void Run()
    {
        var answer = MessageBox.Show(
            "Удалить SLopti с этого компьютера?\n\nБудут удалены: приложение, ярлык на рабочем столе, параметры и запись в списке установленных приложений Windows.",
            "SLopti - удаление", MessageBoxButton.YesNo, MessageBoxImage.Question);
        if (answer != MessageBoxResult.Yes) return;

        try
        {
            string exe = AppInfo.ExePath;
            string dir = Path.GetDirectoryName(exe) ?? "";

            // 1. Ярлык на рабочем столе
            try
            {
                string lnk = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "SLopti.lnk");
                if (File.Exists(lnk)) File.Delete(lnk);
            }
            catch { }

            // 2. Запись в «Установка и удаление программ»
            try
            {
                using var uninstall = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Uninstall", true);
                uninstall?.DeleteSubKeyTree("SLopti", false);
            }
            catch { }

            // 3. Данные приложения
            try
            {
                if (Directory.Exists(SettingsStore.DataDir)) Directory.Delete(SettingsStore.DataDir, true);
            }
            catch { }

            // 4. Папка программы - отложенное удаление после выхода процесса
            if (!string.IsNullOrEmpty(dir) && File.Exists(Path.Combine(dir, "SLopti.exe")))
            {
                try
                {
                    var psi = new ProcessStartInfo
                    {
                        FileName = "cmd.exe",
                        Arguments = $"/d /c timeout /t 2 /nobreak >nul & rmdir /s /q \"{dir}\"",
                        CreateNoWindow = true,
                        UseShellExecute = false,
                        WindowStyle = ProcessWindowStyle.Hidden
                    };
                    Process.Start(psi);
                }
                catch { }
            }

            MessageBox.Show("SLopti удалён. Спасибо, что пользовались!", "SLopti - удаление", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show("Ошибка удаления: " + ex.Message, "SLopti - удаление", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }
}
