namespace SLopti.Core;

using System.Diagnostics;
using System.Text;

/// <summary>Запуск консольных утилит (powercfg, ipconfig, reg, netsh) со скрытым окном.</summary>
public static class ProcessRunner
{
    public static (int ExitCode, string Output, string Error) Run(string fileName, string arguments, int timeoutMs = 20000)
    {
        try
        {
            var psi = new ProcessStartInfo
            {
                FileName = fileName,
                Arguments = arguments,
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true,
                WindowStyle = ProcessWindowStyle.Hidden,
                StandardOutputEncoding = Encoding.UTF8,
                StandardErrorEncoding = Encoding.UTF8
            };
            using var p = Process.Start(psi);
            if (p == null) return (-1, "", "Не удалось запустить процесс");

            var stdOut = p.StandardOutput.ReadToEndAsync();
            var stdErr = p.StandardError.ReadToEndAsync();
            if (!p.WaitForExit(timeoutMs))
            {
                try { p.Kill(true); } catch { }
                return (-2, "", "Таймаут выполнения");
            }
            Task.WaitAll(new Task[] { stdOut, stdErr }, 3000);
            return (p.ExitCode, stdOut.IsCompletedSuccessfully ? stdOut.Result : "", stdErr.IsCompletedSuccessfully ? stdErr.Result : "");
        }
        catch (Exception ex)
        {
            return (-1, "", ex.Message);
        }
    }

    /// <summary>Запуск через cmd с переключением кодовой страницы на UTF-8 (корректная кириллица в выводе).</summary>
    public static (int ExitCode, string Output, string Error) RunCmd(string command, int timeoutMs = 20000)
    {
        return Run("cmd.exe", "/d /c \"chcp 65001>nul & " + command + "\"", timeoutMs);
    }

    public static bool IsProcessRunning(string processName)
    {
        try
        {
            return Process.GetProcessesByName(processName).Length > 0;
        }
        catch
        {
            return false;
        }
    }
}
