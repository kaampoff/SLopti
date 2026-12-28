namespace SLopti.Services;

using SLopti.Core;

/// <summary>Безопасная очистка кэшей и временных файлов с подсчётом освобождённых МБ.</summary>
public static class CleanupService
{
    public sealed class CleanItem
    {
        public string Id = "";
        public string Title = "";
        public string Description = "";
        public List<string> Paths = new();
        public string[] FilePatterns = new[] { "*" };
        public bool DeleteRootFolders = false;
    }

    public static List<CleanItem> GetItems(string rustPath)
    {
        var local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        var temp = Path.GetTempPath();
        var programData = Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData);
        var items = new List<CleanItem>
        {
            new CleanItem
            {
                Id = "dxcache",
                Title = "Кэш шейдеров DirectX",
                Description = "%LocalAppData%\\D3DSCache",
                Paths = { Path.Combine(local, "D3DSCache") },
                DeleteRootFolders = false
            },
            new CleanItem
            {
                Id = "nvidia",
                Title = "Кэш NVIDIA",
                Description = "DXCache, GLCache, NV_Cache",
                Paths =
                {
                    Path.Combine(local, "NVIDIA", "DXCache"),
                    Path.Combine(local, "NVIDIA", "GLCache"),
                    Path.Combine(programData, "NVIDIA Corporation", "NV_Cache")
                }
            },
            new CleanItem
            {
                Id = "amd",
                Title = "Кэш AMD",
                Description = "DxCache, GLCache, DxcCache",
                Paths =
                {
                    Path.Combine(local, "AMD", "DxCache"),
                    Path.Combine(local, "AMD", "GLCache"),
                    Path.Combine(local, "AMD", "DxcCache")
                }
            },
            new CleanItem
            {
                Id = "temp",
                Title = "Временные файлы (%temp%)",
                Description = "Удаляются только незаблокированные файлы",
                Paths = { temp }
            },
            new CleanItem
            {
                Id = "rustlogs",
                Title = "Логи и краш-дампы Rust",
                Description = "Журналы игры и дампы падений RustClient",
                Paths = BuildRustLogPaths(rustPath)
            }
        };
        return items;
    }

    private static List<string> BuildRustLogPaths(string rustPath)
    {
        var list = new List<string>();
        var local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        var temp = Path.GetTempPath();
        list.Add(Path.Combine(local, "Temp", "Rust"));
        list.Add(Path.Combine(temp, "Rust"));
        if (!string.IsNullOrEmpty(rustPath))
        {
            list.Add(Path.Combine(rustPath, "logs"));
            list.Add(Path.Combine(rustPath, "RustClient_Data", "logs"));
        }
        list.Add(Path.Combine(local, "CrashDumps"));
        return list;
    }

    /// <summary>Суммарный размер файлов в папках (МБ).</summary>
    public static double GetSizeMb(CleanItem item)
    {
        long total = 0;
        foreach (var p in item.Paths)
        {
            if (!Directory.Exists(p)) continue;
            try
            {
                foreach (var f in Directory.EnumerateFiles(p, "*", SearchOption.AllDirectories))
                {
                    if (item.Id == "rustlogs" && p.EndsWith("CrashDumps", StringComparison.OrdinalIgnoreCase) && !Path.GetFileName(f).StartsWith("RustClient", StringComparison.OrdinalIgnoreCase)) continue;
                    try { total += new FileInfo(f).Length; } catch { }
                }
            }
            catch { }
        }
        return total / 1024.0 / 1024.0;
    }

    /// <summary>Очищает папки; возвращает освобождённые МБ.</summary>
    public static double Clean(CleanItem item)
    {
        long freed = 0;
        foreach (var p in item.Paths)
        {
            if (!Directory.Exists(p)) continue;
            try
            {
                foreach (var f in Directory.EnumerateFiles(p, "*", SearchOption.AllDirectories).ToList())
                {
                    if (item.Id == "rustlogs" && p.EndsWith("CrashDumps", StringComparison.OrdinalIgnoreCase) && !Path.GetFileName(f).StartsWith("RustClient", StringComparison.OrdinalIgnoreCase)) continue;
                    try
                    {
                        long len = new FileInfo(f).Length;
                        File.SetAttributes(f, FileAttributes.Normal);
                        File.Delete(f);
                        freed += len;
                    }
                    catch { }
                }
                // Удаляем пустые подпапки (кроме корневой)
                try
                {
                    foreach (var d in Directory.EnumerateDirectories(p, "*", SearchOption.AllDirectories).OrderByDescending(x => x.Length).ToList())
                    {
                        try { if (!Directory.EnumerateFileSystemEntries(d).Any()) Directory.Delete(d); } catch { }
                    }
                }
                catch { }
            }
            catch { }
        }
        return freed / 1024.0 / 1024.0;
    }
}
