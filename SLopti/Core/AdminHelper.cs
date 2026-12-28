namespace SLopti.Core;

using System.Diagnostics;
using System.Security.Principal;

/// <summary>Проверка и повышение прав администратора.</summary>
public static class AdminHelper
{
    public static bool IsAdmin
    {
        get
        {
            try
            {
                using var id = WindowsIdentity.GetCurrent();
                var principal = new WindowsPrincipal(id);
                return principal.IsInRole(WindowsBuiltInRole.Administrator);
            }
            catch
            {
                return false;
            }
        }
    }

    /// <summary>Перезапускает SLopti с запросом UAC.</summary>
    public static bool RestartElevated(string extraArgs = "")
    {
        try
        {
            var psi = new ProcessStartInfo
            {
                FileName = AppInfo.ExePath,
                Arguments = extraArgs,
                UseShellExecute = true,
                Verb = "runas"
            };
            Process.Start(psi);
            return true;
        }
        catch
        {
            return false;
        }
    }
}
