namespace SLopti.Services;

using Microsoft.Win32;
using SLopti.Core;

/// <summary>Работа с установкой Steam: пути, libraryfolders.vdf, localconfig.vdf.</summary>
public static class SteamService
{
    public static string GetSteamPath()
    {
        try
        {
            using var k = Registry.CurrentUser.OpenSubKey(@"Software\Valve\Steam");
            var p = k?.GetValue("SteamPath") as string;
            if (!string.IsNullOrEmpty(p) && Directory.Exists(p)) return p.Replace('/', '\\');
        }
        catch { }
        try
        {
            using var k = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\WOW6432Node\Valve\Steam");
            var p = k?.GetValue("InstallPath") as string;
            if (!string.IsNullOrEmpty(p) && Directory.Exists(p)) return p.Replace('/', '\\');
        }
        catch { }
        foreach (var c in new[] { @"C:\Program Files (x86)\Steam", @"C:\Program Files\Steam", @"D:\Steam", @"D:\SteamLibrary" })
            if (Directory.Exists(Path.Combine(c, "steamapps"))) return c;
        return null;
    }

    /// <summary>Список корневых папок библиотек Steam (включая основную).</summary>
    public static List<string> GetLibraryFolders()
    {
        var result = new List<string>();
        var steam = GetSteamPath();
        if (steam == null) return result;
        result.Add(steam);

        var vdf = Path.Combine(steam, "steamapps", "libraryfolders.vdf");
        if (!File.Exists(vdf)) return result;
        try
        {
            foreach (var raw in File.ReadAllLines(vdf))
            {
                var line = raw.Trim();
                if (!line.StartsWith("\"path\"", StringComparison.OrdinalIgnoreCase)) continue;
                var parts = SplitQuoted(line);
                if (parts.Count >= 2 && !string.IsNullOrWhiteSpace(parts[1]))
                {
                    var p = parts[1].Replace("\\\\", "\\").Replace('/', '\\');
                    if (Directory.Exists(p) && !result.Any(x => string.Equals(x, p, StringComparison.OrdinalIgnoreCase)))
                        result.Add(p);
                }
            }
        }
        catch { }
        return result;
    }

    private static List<string> SplitQuoted(string line)
    {
        var parts = new List<string>();
        int i = 0;
        while (i < line.Length)
        {
            if (line[i] == '"')
            {
                int start = i + 1;
                int end = line.IndexOf('"', start);
                if (end < 0) break;
                parts.Add(line.Substring(start, end - start));
                i = end + 1;
            }
            else i++;
        }
        return parts;
    }

    /// <summary>Автопоиск папки Rust через реестр Steam и libraryfolders.vdf.</summary>
    public static string FindRustPath()
    {
        foreach (var lib in GetLibraryFolders())
        {
            var rust = Path.Combine(lib, "steamapps", "common", "Rust");
            if (Directory.Exists(rust)) return rust;
        }
        // Резерв: appmanifest_252490.acf
        foreach (var lib in GetLibraryFolders())
        {
            var acf = Path.Combine(lib, "steamapps", "appmanifest_252490.acf");
            if (!File.Exists(acf)) continue;
            try
            {
                foreach (var raw in File.ReadAllLines(acf))
                {
                    var line = raw.Trim();
                    if (line.StartsWith("\"installdir\"", StringComparison.OrdinalIgnoreCase))
                    {
                        var parts = SplitQuoted(line);
                        if (parts.Count >= 2)
                        {
                            var dir = Path.Combine(lib, "steamapps", "common", parts[1]);
                            if (Directory.Exists(dir)) return dir;
                        }
                    }
                }
            }
            catch { }
        }
        return null;
    }

    /// <summary>Находит localconfig.vdf активного пользователя Steam (самый свежий).</summary>
    public static string FindLocalConfigPath()
    {
        var steam = GetSteamPath();
        if (steam == null) return null;
        var userdata = Path.Combine(steam, "userdata");
        if (!Directory.Exists(userdata)) return null;
        string best = null;
        DateTime bestTime = DateTime.MinValue;
        try
        {
            foreach (var dir in Directory.GetDirectories(userdata))
            {
                var f = Path.Combine(dir, "config", "localconfig.vdf");
                if (!File.Exists(f)) continue;
                var t = File.GetLastWriteTime(f);
                if (t > bestTime) { bestTime = t; best = f; }
            }
        }
        catch { }
        return best;
    }
}
