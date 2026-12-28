namespace SLopti.Services;

using System.Runtime.InteropServices;
using SLopti.Core;

/// <summary>Живой мониторинг ОЗУ и безопасная очистка Standby List (кэш файлов в памяти).</summary>
public static class MemoryCleaner
{
    public sealed record MemoryStatus(uint LoadPercent, ulong TotalBytes, ulong AvailBytes);

    public static MemoryStatus GetStatus()
    {
        try
        {
            var m = new NativeMethods.MEMORYSTATUSEX { dwLength = (uint)Marshal.SizeOf<NativeMethods.MEMORYSTATUSEX>() };
            if (NativeMethods.GlobalMemoryStatusEx(ref m))
                return new MemoryStatus(m.dwMemoryLoad, m.ullTotalPhys, m.ullAvailPhys);
        }
        catch { }
        return new MemoryStatus(0, 0, 0);
    }

    /// <summary>Очищает Standby List (MemoryPurgeStandbyList). Требует прав администратора.</summary>
    public static (bool ok, string message) PurgeStandbyList()
    {
        try
        {
            if (!AdminHelper.IsAdmin)
                return (false, "Нужны права администратора: очистка Standby List требует привилегии SeProfileSingleProcessPrivilege.");

            if (!EnablePrivilege("SeProfileSingleProcessPrivilege"))
                return (false, "Не удалось включить привилегию SeProfileSingleProcessPrivilege.");

            int command = NativeMethods.MemoryPurgeStandbyList;
            int status = NativeMethods.NtSetSystemInformation(NativeMethods.SystemMemoryListInformation, ref command, sizeof(int));
            if (status == 0)
            {
                var s = GetStatus();
                return (true, $"Кэш Standby List очищен. Занято ОЗУ: {s.LoadPercent}%.");
            }
            return (false, $"Система отклонила очистку Standby List (NTSTATUS 0x{status:X8}).");
        }
        catch (Exception ex)
        {
            return (false, "Ошибка очистки ОЗУ: " + ex.Message);
        }
    }

    private static bool EnablePrivilege(string privilegeName)
    {
        IntPtr token = IntPtr.Zero;
        try
        {
            if (!NativeMethods.OpenProcessToken(NativeMethods.GetCurrentProcess(), NativeMethods.TOKEN_ADJUST_PRIVILEGES | NativeMethods.TOKEN_QUERY, out token))
                return false;
            if (!NativeMethods.LookupPrivilegeValue(null, privilegeName, out var luid))
                return false;
            var tp = new NativeMethods.TOKEN_PRIVILEGES
            {
                PrivilegeCount = 1,
                Privilege = new NativeMethods.LUID_AND_ATTRIBUTES { Luid = luid, Attributes = NativeMethods.SE_PRIVILEGE_ENABLED }
            };
            bool ok = NativeMethods.AdjustTokenPrivileges(token, false, ref tp, Marshal.SizeOf<NativeMethods.TOKEN_PRIVILEGES>(), IntPtr.Zero, IntPtr.Zero);
            int err = Marshal.GetLastWin32Error();
            return ok && err == 0;
        }
        finally
        {
            if (token != IntPtr.Zero) NativeMethods.CloseHandle(token);
        }
    }
}
