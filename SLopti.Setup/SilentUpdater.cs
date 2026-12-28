namespace SLopti.Setup;

using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Text.Json;
using System.Threading;
using Microsoft.Win32;

/// <summary>
/// Тихий режим обновления: SLopti-Setup.exe --update (или --silent).
/// Ждёт завершения SLopti.exe, молча распаковывает новый SLopti.exe в папку установки
/// (settings.json, пресеты прицела и бэкапы не трогаются), обновляет запись в реестре и запускает SLopti.exe.
/// </summary>
public static class SilentUpdater
{
    public static int Run()
    {
        try
        {
            string installDir = ResolveInstallDir();
            WaitForAppExit(TimeSpan.FromSeconds(20));
            Directory.CreateDirectory(installDir);
            string exePath = Path.Combine(installDir, "SLopti.exe");

            using (var res = Assembly.GetExecutingAssembly().GetManifestResourceStream("SLopti.exe"))
            {
                if (res == null) return 2;
                string tmp = exePath + ".new";
                using (var fs = File.Create(tmp)) res.CopyTo(fs);

                bool replaced = false;
                for (int i = 0; i < 24 && !replaced; i++)
                {
                    try { File.Copy(tmp, exePath, true); replaced = true; }
                    catch { Thread.Sleep(500); }
                }
                try { File.Delete(tmp); } catch { }
                if (!replaced) return 3;
            }

            RefreshUninstall(exePath, installDir);
            try
            {
                Process.Start(new ProcessStartInfo(exePath) { UseShellExecute = true, WorkingDirectory = installDir });
            }
            catch { return 4; }
            return 0;
        }
        catch
        {
            return 1;
        }
    }

    /// <summary>Папка установки: из settings.json (InstallDir), из пути запущенного SLopti.exe или %LocalAppData%\SLopti.</summary>
    private static string ResolveInstallDir()
    {
        string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        string defaultDir = Path.Combine(local, "SLopti");

        // 1. Путь из настроек, сохранённых установщиком
        try
        {
            string settings = Path.Combine(defaultDir, "settings.json");
            if (File.Exists(settings))
            {
                using var doc = JsonDocument.Parse(File.ReadAllText(settings));
                if (doc.RootElement.TryGetProperty("InstallDir", out var dirEl))
                {
                    string dir = dirEl.GetString();
                    if (!string.IsNullOrWhiteSpace(dir) && Path.IsPathRooted(dir)) return dir;
                }
            }
        }
        catch { }

        // 2. Папка запущенного процесса SLopti.exe (если приложение ещё не закрылось)
        try
        {
            foreach (var p in Process.GetProcessesByName("SLopti"))
            {
                try
                {
                    string file = p.MainModule?.FileName;
                    string dir = string.IsNullOrEmpty(file) ? null : Path.GetDirectoryName(file);
                    if (!string.IsNullOrEmpty(dir)) return dir;
                }
                catch { }
                finally { p.Dispose(); }
            }
        }
        catch { }

        // 3. Папка по умолчанию
        return defaultDir;
    }

    private static void WaitForAppExit(TimeSpan timeout)
    {
        var sw = Stopwatch.StartNew();
        while (sw.Elapsed < timeout)
        {
            var procs = Process.GetProcessesByName("SLopti");
            if (procs.Length == 0) return;
            foreach (var p in procs) p.Dispose();
            Thread.Sleep(300);
        }
        foreach (var p in Process.GetProcessesByName("SLopti"))
        {
            try { p.CloseMainWindow(); } catch { }
        }
        Thread.Sleep(1500);
        foreach (var p in Process.GetProcessesByName("SLopti"))
        {
            try { if (!p.HasExited) p.Kill(); } catch { }
        }
        Thread.Sleep(500);
    }

    private static void RefreshUninstall(string exePath, string dir)
    {
        try
        {
            using var key = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Uninstall\SLopti");
            if (key == null) return;
            long sizeKb = Math.Max(1, new FileInfo(exePath).Length / 1024);
            key.SetValue("DisplayName", "SLopti");
            key.SetValue("DisplayVersion", SetupInfo.Version);
            key.SetValue("Publisher", "kaampoff");
            key.SetValue("DisplayIcon", exePath + ",0");
            key.SetValue("InstallLocation", dir);
            key.SetValue("UninstallString", $"\"{exePath}\" --uninstall");
            key.SetValue("QuietUninstallString", $"\"{exePath}\" --uninstall");
            key.SetValue("EstimatedSize", (int)sizeKb, RegistryValueKind.DWord);
            key.SetValue("NoModify", 1, RegistryValueKind.DWord);
            key.SetValue("NoRepair", 1, RegistryValueKind.DWord);
            key.SetValue("InstallDate", DateTime.Now.ToString("yyyyMMdd"));
            key.SetValue("URLInfoAbout", "https://github.com/kaampoff/SLopti");
            key.SetValue("HelpLink", "https://github.com/kaampoff/SLopti");
        }
        catch { }
    }
}
