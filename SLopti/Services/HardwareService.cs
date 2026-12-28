namespace SLopti.Services;

using Microsoft.Win32;
using SLopti.Core;
using System.Management;

/// <summary>Сбор данных о железе и системных настройках через WMI и реестр.</summary>
public static class HardwareService
{
    public sealed class GpuInfo
    {
        public string Name = "";
        public string Vendor = "";
        public long VramBytes;
        public bool IsIntegrated;
        public bool IsActive;
    }

    public sealed class DiskInfo
    {
        public string Letter = "";
        public string Model = "";
        public string Type = "???"; // SSD / HDD / ???
        public bool IsSsd;
        public bool IsKnown;
        public long SizeBytes;
    }

    public sealed class Report
    {
        public string CpuName = "-";
        public int CpuCores;
        public int CpuThreads;
        public int CpuMaxMhz;
        public List<GpuInfo> Gpus = new();
        public string ActiveGpuName = "-";
        public bool HasIntegrated;
        public bool HasDiscrete;
        public bool ActiveIsDiscrete;
        public long RamTotalBytes;
        public int RamSlotsUsed;
        public int RamSlotsTotal;
        public int RamSpeedMhz;
        public List<DiskInfo> Disks = new();
        public string SteamPath;
        public string LocalConfigPath;
        public string RustPath;
        public string PowerSchemeGuid = "";
        public string PowerSchemeName = "-";
        public bool PowerIsHighPerformance;
        public bool HagsEnabled;
        public string LaunchOptions = "";
        public List<string> LaunchOptionIssues = new();
        public bool WindowsOnSsd;
        public bool PagefileOnSsd;
        public bool RustOnSsd;
        public string WindowsDrive = "";
        public string PagefileDrive = "";
        public string RustDrive = "";
        public bool WindowsDiskKnown;
        public bool PagefileDiskKnown;
        public bool RustDiskKnown;
    }

    public static Report Scan()
    {
        var r = new Report();
        try { ScanCpu(r); } catch { }
        try { ScanGpu(r); } catch { }
        try { ScanRam(r); } catch { }
        try { r.PowerSchemeGuid = GetActiveSchemeGuid(); } catch { }
        try { r.PowerSchemeName = SchemeName(r.PowerSchemeGuid); } catch { }
        r.PowerIsHighPerformance = r.PowerSchemeGuid == "8c5e7fda-e8bf-4a96-9a85-a6e23a8c635c"
                                  || r.PowerSchemeGuid == "e9a42b02-d5df-448d-aa00-03f14749eb61";
        try { r.HagsEnabled = GetHags(); } catch { }
        try
        {
            r.SteamPath = SteamService.GetSteamPath();
            r.LocalConfigPath = SteamService.FindLocalConfigPath();
            r.RustPath = SteamService.FindRustPath();
            r.LaunchOptions = LaunchOptionsService.ReadLaunchOptions(r.LocalConfigPath);
            r.LaunchOptionIssues = LaunchOptionsService.Audit(r.LaunchOptions);
        }
        catch { }
        try { ScanDisks(r); } catch { }
        return r;
    }

    private static void ScanCpu(Report r)
    {
        using var searcher = new ManagementObjectSearcher("SELECT Name, NumberOfCores, NumberOfLogicalProcessors, MaxClockSpeed FROM Win32_Processor");
        foreach (ManagementObject o in searcher.Get())
        {
            r.CpuName = o["Name"]?.ToString()?.Trim() ?? "";
            r.CpuCores = Convert.ToInt32(o["NumberOfCores"] ?? 0);
            r.CpuThreads = Convert.ToInt32(o["NumberOfLogicalProcessors"] ?? 0);
            r.CpuMaxMhz = Convert.ToInt32(o["MaxClockSpeed"] ?? 0);
            break;
        }
        if (r.CpuCores == 0) r.CpuCores = 1;
        if (r.CpuThreads == 0) r.CpuThreads = Environment.ProcessorCount;
    }

    private static void ScanGpu(Report r)
    {
        using var searcher = new ManagementObjectSearcher("SELECT Name, AdapterRAM, DriverVersion, VideoModeDescription FROM Win32_VideoController");
        var list = new List<GpuInfo>();
        foreach (ManagementObject o in searcher.Get())
        {
            var name = (o["Name"]?.ToString() ?? "").Trim();
            if (string.IsNullOrEmpty(name) || name.Contains("Virtual", StringComparison.OrdinalIgnoreCase)) continue;
            long vram = Convert.ToInt64(o["AdapterRAM"] ?? 0); // может быть усечённым (32-бит)
            vram = GetVramFromRegistry(name, vram);
            bool integrated = IsIntegrated(name);
            list.Add(new GpuInfo
            {
                Name = name,
                IsIntegrated = integrated,
                VramBytes = vram,
                Vendor = IdentifyVendor(name),
                IsActive = !string.IsNullOrWhiteSpace(o["VideoModeDescription"]?.ToString())
            });
        }
        r.Gpus = list;
        r.HasIntegrated = list.Any(g => g.IsIntegrated);
        r.HasDiscrete = list.Any(g => !g.IsIntegrated);
        var active = list.FirstOrDefault(g => g.IsActive) ?? list.FirstOrDefault();
        r.ActiveGpuName = active?.Name ?? "-";
        r.ActiveIsDiscrete = active != null && !active.IsIntegrated;
    }

    private static bool IsIntegrated(string name)
    {
        foreach (var k in new[] { "Intel", "UHD", "HD Graphics", "Iris", "Radeon(TM) Graphics", "Radeon Graphics", "PowerVR", "Celeron" })
            if (name.Contains(k, StringComparison.OrdinalIgnoreCase) && !name.Contains("GT", StringComparison.OrdinalIgnoreCase)) return true;
        if (name.Contains("Radeon RX", StringComparison.OrdinalIgnoreCase)) return false;
        return false;
    }

    private static string IdentifyVendor(string name)
    {
        if (name.Contains("NVIDIA", StringComparison.OrdinalIgnoreCase) || name.Contains("GeForce", StringComparison.OrdinalIgnoreCase) || name.Contains("RTX", StringComparison.OrdinalIgnoreCase) || name.Contains("GTX", StringComparison.OrdinalIgnoreCase)) return "NVIDIA";
        if (name.Contains("AMD", StringComparison.OrdinalIgnoreCase) || name.Contains("Radeon", StringComparison.OrdinalIgnoreCase) || name.Contains("RX ", StringComparison.OrdinalIgnoreCase)) return "AMD";
        if (name.Contains("Intel", StringComparison.OrdinalIgnoreCase)) return "Intel";
        return "Другая";
    }

    private static long GetVramFromRegistry(string name, long fallback)
    {
        try
        {
            using var key = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Control\Class\{4d36e968-e325-11ce-bfc1-08002be10318}");
            if (key == null) return fallback;
            foreach (var sub in key.GetSubKeyNames())
            {
                using var s = key.OpenSubKey(sub);
                var hw = s?.GetValue("HardwareInformation.qwMemorySize");
                var desc = s?.GetValue("DriverDesc") as string;
                long bytes = 0;
                if (hw is int i) bytes = (long)(uint)i; // 32-бит - возможна потеря
                else if (hw is long l) bytes = l;
                if (bytes > 0 && desc != null && name.Contains(desc.Split(' ')[0], StringComparison.OrdinalIgnoreCase) || bytes > 0 && desc != null && desc.Contains(name.Split(' ')[0], StringComparison.OrdinalIgnoreCase))
                    return bytes;
            }
        }
        catch { }
        return fallback;
    }

    private static void ScanRam(Report r)
    {
        r.RamTotalBytes = (long)NativeMethods.GetTotalPhysicalMemory();
        int used = 0, total = 0;
        int speed = 0;
        using var searcher = new ManagementObjectSearcher("SELECT Capacity, Speed, ConfiguredClockSpeed FROM Win32_PhysicalMemory");
        foreach (ManagementObject o in searcher.Get())
        {
            total++;
            var cap = Convert.ToInt64(o["Capacity"] ?? 0);
            if (cap > 0) used++;
            var sp = Convert.ToInt32(o["Speed"] ?? 0);
            if (sp > 0) speed = Math.Max(speed, sp);
            var cs = Convert.ToInt32(o["ConfiguredClockSpeed"] ?? 0);
            if (cs > 0) speed = Math.Max(speed, cs);
        }
        r.RamSlotsUsed = used;
        r.RamSlotsTotal = total;
        r.RamSpeedMhz = speed;
    }

    private static void ScanDisks(Report r)
    {
        // Модель и индекс физического диска для каждой буквы через WMI-ассоциации
        var letterToModel = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var letterToIndex = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        foreach (var drive in DriveInfo.GetDrives().Where(d => d.IsReady && d.DriveType == DriveType.Fixed))
        {
            var letter = drive.Name.TrimEnd('\\');
            try
            {
                var q1 = new ObjectQuery($"ASSOCIATORS OF {{Win32_LogicalDisk.DeviceID='{letter}'}} WHERE AssocClass=Win32_LogicalDiskToPartition");
                using var s1 = new ManagementObjectSearcher(q1);
                foreach (ManagementObject part in s1.Get())
                {
                    var partId = part["DeviceID"]?.ToString();
                    if (string.IsNullOrEmpty(partId)) continue;
                    var q2 = new ObjectQuery($"ASSOCIATORS OF {{Win32_DiskPartition.DeviceID='{partId}'}} WHERE AssocClass=Win32_DiskDriveToDiskPartition");
                    using var s2 = new ManagementObjectSearcher(q2);
                    foreach (ManagementObject drv in s2.Get())
                    {
                        var model = drv["Model"]?.ToString()?.Trim();
                        if (!string.IsNullOrEmpty(model)) letterToModel[letter] = model;
                        if (int.TryParse(drv["Index"]?.ToString(), out int idx)) letterToIndex[letter] = idx;
                        break;
                    }
                    break;
                }
            }
            catch { }
        }

        // Тип накопителя: IOCTL StorageDeviceSeekPenaltyProperty работает без прав администратора
        // (запрос MSFT_PhysicalDisk через System.Management в .NET 8 падает с ошибкой параметра)
        foreach (var drive in DriveInfo.GetDrives().Where(d => d.IsReady && d.DriveType == DriveType.Fixed))
        {
            var letter = drive.Name.TrimEnd('\\');
            bool? ssd = NativeMethods.IsDriveSsd(letter);
            if (ssd == null && letterToIndex.TryGetValue(letter, out int physIndex))
                ssd = NativeMethods.IsDriveSsd("PhysicalDrive" + physIndex);
            string type = ssd == true ? "SSD" : ssd == false ? "HDD" : "???";
            r.Disks.Add(new DiskInfo
            {
                Letter = letter,
                Model = letterToModel.GetValueOrDefault(letter, ""),
                Type = type,
                IsSsd = ssd == true,
                IsKnown = ssd != null,
                SizeBytes = drive.TotalSize
            });
        }

        DiskInfo Find(string letter) => string.IsNullOrEmpty(letter)
            ? null
            : r.Disks.FirstOrDefault(x => string.Equals(x.Letter, letter, StringComparison.OrdinalIgnoreCase));

        var windowsDrive = (Path.GetPathRoot(Environment.SystemDirectory) ?? "C:\\").TrimEnd('\\');
        r.WindowsDrive = windowsDrive;
        var wd = Find(windowsDrive) ?? Find("C:");
        r.WindowsDiskKnown = wd?.IsKnown == true;
        r.WindowsOnSsd = wd?.IsSsd == true;

        var pagefileDrive = "";
        try
        {
            using var pf = new ManagementObjectSearcher("SELECT Name FROM Win32_PageFileUsage");
            foreach (ManagementObject o in pf.Get())
            {
                var name = o["Name"]?.ToString();
                if (!string.IsNullOrEmpty(name) && name.Length >= 2) { pagefileDrive = name.Substring(0, 2); break; }
            }
        }
        catch { }
        if (string.IsNullOrEmpty(pagefileDrive)) pagefileDrive = windowsDrive;
        r.PagefileDrive = pagefileDrive;
        var pd = Find(pagefileDrive);
        r.PagefileDiskKnown = pd?.IsKnown == true;
        r.PagefileOnSsd = pd?.IsSsd == true;

        if (!string.IsNullOrEmpty(r.RustPath))
        {
            var rustRoot = Path.GetPathRoot(r.RustPath);
            if (!string.IsNullOrEmpty(rustRoot))
            {
                r.RustDrive = rustRoot.TrimEnd('\\');
                var rd = Find(r.RustDrive);
                r.RustDiskKnown = rd?.IsKnown == true;
                r.RustOnSsd = rd?.IsSsd == true;
            }
        }
    }

    public static string GetActiveSchemeGuid()
    {
        try
        {
            using var k = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Control\Power\User\PowerSchemes");
            return k?.GetValue("ActivePowerScheme")?.ToString() ?? "";
        }
        catch { return ""; }
    }

    public static string SchemeName(string guid) => guid?.ToLowerInvariant() switch
    {
        "381b4222-f694-41f0-9685-ff5bb260df2e" => "Баланс",
        "8c5e7fda-e8bf-4a96-9a85-a6e23a8c635c" => "Высокая производительность",
        "a1841308-3541-4fab-bc81-f71556f20b4a" => "Экономия энергии",
        "e9a42b02-d5df-448d-aa00-03f14749eb61" => "Максимальная производительность",
        var g when !string.IsNullOrEmpty(g) => g,
        _ => "-"
    };

    public static bool GetHags()
    {
        try
        {
            using var k = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Control\GraphicsDrivers");
            var v = k?.GetValue("HwSchMode");
            return v is int i && i == 2;
        }
        catch { return false; }
    }

    public static bool SetHags(bool enable)
    {
        try
        {
            using var k = Registry.LocalMachine.CreateSubKey(@"SYSTEM\CurrentControlSet\Control\GraphicsDrivers");
            if (k == null) return false;
            k.SetValue("HwSchMode", enable ? 2 : 1, RegistryValueKind.DWord);
            return true;
        }
        catch { return false; }
    }

    private static void GetVramFromRegistryHeuristic(string name, long fallback) { }
}
