namespace SLopti.Services;

using Microsoft.Win32;
using SLopti.Core;

/// <summary>Системные и сетевые твики Windows с экспортом реестра в .reg и откатом.</summary>
public static class TweaksService
{
    public sealed class TweakInfo
    {
        public string Id = "";
        public string Title = "";
        public string Description = "";
        public bool RequiresAdmin;
        public Func<bool> IsApplied;
        public Func<(bool ok, string message)> Apply;
        public string[] RegistryKeysToBackup = Array.Empty<string>();
    }

    public static List<TweakInfo> All() => new()
    {
        new TweakInfo
        {
            Id = "powerplan",
            Title = "Схема питания «Максимальная производительность»",
            Description = "Активирует скрытую схему Ultimate Performance и отключает энергосбережение процессора. Требует прав администратора.",
            RequiresAdmin = true,
            IsApplied = () => HardwareService.GetActiveSchemeGuid() is "8c5e7fda-e8bf-4a96-9a85-a6e23a8c635c" or "e9a42b02-d5df-448d-aa00-03f14749eb61",
            Apply = ApplyPowerPlan
        },
        new TweakInfo
        {
            Id = "gamedvr",
            Title = "Отключить Game Bar и Xbox Game DVR",
            Description = "Убирает фоновую запись и оверлей Xbox, которые создают микро-фризы в Rust.",
            RequiresAdmin = false,
            IsApplied = () => ReadDword(Registry.CurrentUser, @"System\GameConfigStore", "GameDVR_Enabled") == 0,
            Apply = ApplyGameDvr,
            RegistryKeysToBackup = new[] { @"HKCU\System\GameConfigStore", @"HKCU\Software\Microsoft\Windows\CurrentVersion\GameDVR" }
        },
        new TweakInfo
        {
            Id = "hags",
            Title = "Аппаратное ускорение планирования GPU (HAGS)",
            Description = "Включает HwSchMode = 2. Снижает задержку ввода на современных видеокартах. Требуется перезагрузка.",
            RequiresAdmin = true,
            IsApplied = () => HardwareService.GetHags(),
            Apply = ApplyHags,
            RegistryKeysToBackup = new[] { @"HKLM\SYSTEM\CurrentControlSet\Control\GraphicsDrivers" }
        },
        new TweakInfo
        {
            Id = "ifeo",
            Title = "Приоритет CPU и IO для RustClient.exe",
            Description = "Через Image File Execution Options задаёт высокий приоритет CPU и ввода-вывода для процесса игры.",
            RequiresAdmin = true,
            IsApplied = () => ReadDword(Registry.LocalMachine, @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Image File Execution Options\RustClient.exe\PerfOptions", "CpuPriorityClass") == 3,
            Apply = ApplyIfeo,
            RegistryKeysToBackup = new[] { @"HKLM\SOFTWARE\Microsoft\Windows NT\CurrentVersion\Image File Execution Options\RustClient.exe" }
        },
        new TweakInfo
        {
            Id = "mouseaccel",
            Title = "Отключить акселерацию мыши",
            Description = "Обнуляет MouseSpeed, MouseThreshold1 и MouseThreshold2 в реестре (аналог снятия галочки «Повышение точности указателя»).",
            RequiresAdmin = false,
            IsApplied = () => ReadString(Registry.CurrentUser, @"Control Panel\Mouse", "MouseSpeed") == "0",
            Apply = ApplyMouseAccel,
            RegistryKeysToBackup = new[] { @"HKCU\Control Panel\Mouse" }
        },
        new TweakInfo
        {
            Id = "prioritysep",
            Title = "Win32PrioritySeparation = 26 (hex)",
            Description = "Квантование процессора с приоритетом активному окну (0x1A) — классический твик для стабильного FPS в играх.",
            RequiresAdmin = true,
            IsApplied = () => ReadDword(Registry.LocalMachine, @"SYSTEM\CurrentControlSet\Control\PriorityControl", "Win32PrioritySeparation") == 0x1A,
            Apply = ApplyPrioritySep,
            RegistryKeysToBackup = new[] { @"HKLM\SYSTEM\CurrentControlSet\Control\PriorityControl" }
        },
        new TweakInfo
        {
            Id = "nagle",
            Title = "Отключить алгоритм Нейгла (TcpAckFrequency / TCPNoDelay)",
            Description = "Устанавливает TcpAckFrequency = 1 и TCPNoDelay = 1 для всех сетевых интерфейсов. Снижает задержку пакетов.",
            RequiresAdmin = true,
            IsApplied = () => CheckNagleDisabled(),
            Apply = ApplyNagle,
            RegistryKeysToBackup = new[] { @"HKLM\SYSTEM\CurrentControlSet\Services\Tcpip\Parameters\Interfaces" }
        },
        new TweakInfo
        {
            Id = "dns",
            Title = "Сброс DNS-кэша",
            Description = "Выполняет ipconfig /flushdns и очищает локальный кэш DNS. Безопасно в любой момент.",
            RequiresAdmin = false,
            IsApplied = () => false,
            Apply = ApplyDnsReset
        }
    };

    // ---------- Чтение/запись реестра ----------
    public static int? ReadDword(RegistryKey root, string path, string name)
    {
        try
        {
            using var k = root.OpenSubKey(path);
            var v = k?.GetValue(name);
            if (v is int i) return i;
            return null;
        }
        catch { return null; }
    }

    public static string ReadString(RegistryKey root, string path, string name)
    {
        try
        {
            using var k = root.OpenSubKey(path);
            return k?.GetValue(name) as string;
        }
        catch { return null; }
    }

    // ---------- Твики ----------
    private static (bool, string) ApplyPowerPlan()
    {
        if (!AdminHelper.IsAdmin) return (false, "Нужны права администратора: перезапустите SLopti от имени администратора.");
        string ultimate = "e9a42b02-d5df-448d-aa00-03f14749eb61";
        var (code, _, _) = ProcessRunner.Run("powercfg", $"/setactive {ultimate}", 10000);
        if (code != 0)
        {
            // создаём схему при необходимости
            ProcessRunner.Run("powercfg", $"-duplicatescheme {ultimate}", 10000);
            (code, _, _) = ProcessRunner.Run("powercfg", $"/setactive {ultimate}", 10000);
        }
        if (code != 0)
        {
            (code, _, _) = ProcessRunner.Run("powercfg", "/setactive 8c5e7fda-e8bf-4a96-9a85-a6e23a8c635c", 10000);
        }
        return code == 0 ? (true, "Схема питания переключена на «Максимальная производительность».") : (false, "Не удалось переключить схему питания.");
    }

    private static (bool, string) ApplyGameDvr()
    {
        try
        {
            using (var k = Registry.CurrentUser.CreateSubKey(@"System\GameConfigStore"))
            {
                k?.SetValue("GameDVR_Enabled", 0, RegistryValueKind.DWord);
                k?.SetValue("GameDVR_FSEBehaviorMode", 2, RegistryValueKind.DWord);
                k?.SetValue("GameDVR_HonorUserFSEBehaviorMode", 1, RegistryValueKind.DWord);
                k?.SetValue("GameDVR_DXGIHonorFSEWindowsCompatible", 1, RegistryValueKind.DWord);
            }
            using (var k = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\GameDVR"))
                k?.SetValue("AppCaptureEnabled", 0, RegistryValueKind.DWord);
            try
            {
                using var p = Registry.LocalMachine.CreateSubKey(@"SOFTWARE\Policies\Microsoft\Windows\GameDVR");
                p?.SetValue("AllowGameDVR", 0, RegistryValueKind.DWord);
            }
            catch { }
            return (true, "Game Bar и Xbox Game DVR отключены.");
        }
        catch (Exception ex) { return (false, "Ошибка: " + ex.Message); }
    }

    private static (bool, string) ApplyHags()
    {
        if (!AdminHelper.IsAdmin) return (false, "Нужны права администратора.");
        return HardwareService.SetHags(true) ? (true, "HAGS включён (HwSchMode = 2). Перезагрузите ПК для применения.") : (false, "Не удалось записать HwSchMode.");
    }

    private static (bool, string) ApplyIfeo()
    {
        if (!AdminHelper.IsAdmin) return (false, "Нужны права администратора.");
        try
        {
            using var k = Registry.LocalMachine.CreateSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Image File Execution Options\RustClient.exe\PerfOptions");
            k?.SetValue("CpuPriorityClass", 3, RegistryValueKind.DWord); // High
            k?.SetValue("IoPriority", 3, RegistryValueKind.DWord);      // High
            k?.SetValue("PagePriority", 5, RegistryValueKind.DWord);
            return (true, "Приоритет для RustClient.exe установлен (CPU: High, I/O: High).");
        }
        catch (Exception ex) { return (false, "Ошибка: " + ex.Message); }
    }

    private static (bool, string) ApplyMouseAccel()
    {
        try
        {
            using var k = Registry.CurrentUser.OpenSubKey(@"Control Panel\Mouse", true);
            if (k == null) return (false, "Ключ мыши не найден.");
            k.SetValue("MouseSpeed", "0");
            k.SetValue("MouseThreshold1", "0");
            k.SetValue("MouseThreshold2", "0");
            return (true, "Акселерация мыши отключена (перезайдите в систему для полного применения).");
        }
        catch (Exception ex) { return (false, "Ошибка: " + ex.Message); }
    }

    private static (bool, string) ApplyPrioritySep()
    {
        if (!AdminHelper.IsAdmin) return (false, "Нужны права администратора.");
        try
        {
            using var k = Registry.LocalMachine.CreateSubKey(@"SYSTEM\CurrentControlSet\Control\PriorityControl");
            k?.SetValue("Win32PrioritySeparation", 0x1A, RegistryValueKind.DWord);
            return (true, "Win32PrioritySeparation установлен в 26 (hex 0x1A).");
        }
        catch (Exception ex) { return (false, "Ошибка: " + ex.Message); }
    }

    private static List<string> GetInterfaceGuids()
    {
        var result = new List<string>();
        try
        {
            using var k = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Services\Tcpip\Parameters\Interfaces");
            if (k == null) return result;
            result.AddRange(k.GetSubKeyNames());
        }
        catch { }
        return result;
    }

    private static bool CheckNagleDisabled()
    {
        try
        {
            bool any = false;
            foreach (var guid in GetInterfaceGuids())
            {
                using var k = Registry.LocalMachine.OpenSubKey($@"SYSTEM\CurrentControlSet\Services\Tcpip\Parameters\Interfaces\{guid}");
                if (k == null) continue;
                // только активные интерфейсы (с IP или DHCP)
                if (k.GetValue("DhcpIPAddress") == null && k.GetValue("IPAddress") == null) continue;
                any = true;
                if (ReadDword(Registry.LocalMachine, $@"SYSTEM\CurrentControlSet\Services\Tcpip\Parameters\Interfaces\{guid}", "TcpAckFrequency") != 1) return false;
                if (ReadDword(Registry.LocalMachine, $@"SYSTEM\CurrentControlSet\Services\Tcpip\Parameters\Interfaces\{guid}", "TCPNoDelay") != 1) return false;
            }
            return any;
        }
        catch { return false; }
    }

    private static (bool, string) ApplyNagle()
    {
        if (!AdminHelper.IsAdmin) return (false, "Нужны права администратора.");
        try
        {
            int count = 0;
            foreach (var guid in GetInterfaceGuids())
            {
                try
                {
                    using var k = Registry.LocalMachine.OpenSubKey($@"SYSTEM\CurrentControlSet\Services\Tcpip\Parameters\Interfaces\{guid}", true);
                    if (k == null) continue;
                    if (k.GetValue("DhcpIPAddress") == null && k.GetValue("IPAddress") == null) continue;
                    k.SetValue("TcpAckFrequency", 1, RegistryValueKind.DWord);
                    k.SetValue("TCPNoDelay", 1, RegistryValueKind.DWord);
                    k.SetValue("TcpDelAckTicks", 0, RegistryValueKind.DWord);
                    count++;
                }
                catch { }
            }
            return count > 0 ? (true, $"Алгоритм Нейгла отключён для {count} интерфейс(ов). Перезагрузите ПК.")
                             : (false, "Активные сетевые интерфейсы не найдены.");
        }
        catch (Exception ex) { return (false, "Ошибка: " + ex.Message); }
    }

    private static (bool, string) ApplyDnsReset()
    {
        var (code, _, _) = ProcessRunner.RunCmd("ipconfig /flushdns", 15000);
        return code == 0 ? (true, "DNS-кэш очищен (ipconfig /flushdns).") : (false, "Не удалось очистить DNS-кэш.");
    }

    // ---------- Экспорт и откат реестра ----------
    public static string BackupRegistryKeys(TweakInfo tweak)
    {
        if (tweak.RegistryKeysToBackup == null || tweak.RegistryKeysToBackup.Length == 0) return null;
        try
        {
            var dir = Path.Combine(SettingsStore.BackupsDir, "Registry", DateTime.Now.ToString("yyyyMMdd-HHmmss-fff") + "_" + tweak.Id);
            Directory.CreateDirectory(dir);
            var exported = new List<string>();
            foreach (var key in tweak.RegistryKeysToBackup)
            {
                var safeName = key.Replace("\\", "_").Replace(":", "") + ".reg";
                var file = Path.Combine(dir, safeName);
                var (code, _, _) = ProcessRunner.Run("reg.exe", $"export \"{key}\" \"{file}\" /y", 15000);
                if (code == 0 && File.Exists(file)) exported.Add(key);
            }
            File.WriteAllLines(Path.Combine(dir, "keys.txt"), exported);
            return dir;
        }
        catch { return null; }
    }

    public static string GetLatestRegistryBackupDir()
    {
        try
        {
            var root = Path.Combine(SettingsStore.BackupsDir, "Registry");
            if (!Directory.Exists(root)) return null;
            return Directory.GetDirectories(root).OrderByDescending(d => d).FirstOrDefault();
        }
        catch { return null; }
    }

    public static (bool ok, string message) RestoreLatestRegistryBackup()
    {
        var dir = GetLatestRegistryBackupDir();
        if (dir == null) return (false, "Резервных копий реестра нет.");
        int restored = 0, failed = 0;
        foreach (var file in Directory.GetFiles(dir, "*.reg"))
        {
            var (code, _, _) = ProcessRunner.Run("reg.exe", $"import \"{file}\"", 15000);
            if (code == 0) restored++; else failed++;
        }
        return (failed == 0 && restored > 0, $"Восстановлено веток реестра: {restored}" + (failed > 0 ? $", ошибок: {failed} (возможно, нужны права администратора)" : ""));
    }
}
