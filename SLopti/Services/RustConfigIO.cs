namespace SLopti.Services;

using SLopti.Core;

/// <summary>Файловые операции с client.cfg и keys.cfg (с авто-бэкапом).</summary>
public static class RustConfigIO
{
    public static string CfgDir(string rustPath) => Path.Combine(rustPath, "cfg");
    public static string ClientCfg(string rustPath) => Path.Combine(CfgDir(rustPath), "client.cfg");
    public static string KeysCfg(string rustPath) => Path.Combine(CfgDir(rustPath), "keys.cfg");

    public static (bool ok, string message) WriteClientCfg(string rustPath, IReadOnlyDictionary<string, string> updates)
    {
        try
        {
            if (string.IsNullOrEmpty(rustPath)) return (false, "Папка Rust не найдена.");
            var path = ClientCfg(rustPath);
            Directory.CreateDirectory(CfgDir(rustPath));
            string text = File.Exists(path) ? File.ReadAllText(path) : "";
            if (File.Exists(path)) BackupService.BackupFile(path, "RustConfig");
            else BackupService.BackupContent(path, "", "RustConfig");

            var parsed = RustConfigService.Parse(text);
            var merged = RustConfigService.Merge(parsed, updates);
            File.WriteAllText(path, merged, new System.Text.UTF8Encoding(false));
            return (true, $"client.cfg обновлён ({updates.Count} параметров). Резервная копия сохранена.");
        }
        catch (Exception ex)
        {
            return (false, "Ошибка записи client.cfg: " + ex.Message);
        }
    }

    public static (bool ok, string message) WriteKeysCfg(string rustPath, IReadOnlyDictionary<string, string> binds)
    {
        try
        {
            if (string.IsNullOrEmpty(rustPath)) return (false, "Папка Rust не найдена.");
            var path = KeysCfg(rustPath);
            Directory.CreateDirectory(CfgDir(rustPath));
            string text = File.Exists(path) ? File.ReadAllText(path) : "";
            if (File.Exists(path)) BackupService.BackupFile(path, "RustConfig");
            else BackupService.BackupContent(path, "", "RustConfig");

            var merged = RustConfigService.MergeBinds(text, binds);
            File.WriteAllText(path, merged, new System.Text.UTF8Encoding(false));
            return (true, $"keys.cfg обновлён: добавлено/заменено биндов — {binds.Count}. Личные бинды сохранены.");
        }
        catch (Exception ex)
        {
            return (false, "Ошибка записи keys.cfg: " + ex.Message);
        }
    }

    public static Dictionary<string, string> ReadClientCfg(string rustPath)
    {
        var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        try
        {
            if (string.IsNullOrEmpty(rustPath)) return result;
            var path = ClientCfg(rustPath);
            if (!File.Exists(path)) return result;
            var parsed = RustConfigService.Parse(File.ReadAllText(path));
            foreach (var k in parsed.Keys) result[k.key] = k.value;
        }
        catch { }
        return result;
    }

    public static List<string> ReadKeysBinds(string rustPath)
    {
        try
        {
            if (string.IsNullOrEmpty(rustPath)) return new List<string>();
            var path = KeysCfg(rustPath);
            if (!File.Exists(path)) return new List<string>();
            return RustConfigService.ReadBinds(File.ReadAllText(path));
        }
        catch { return new List<string>(); }
    }

    public static bool RestoreLatestClientCfg(string rustPath, out string message)
    {
        var path = ClientCfg(rustPath);
        if (BackupService.RestoreLatest("client.cfg", path, "RustConfig"))
        {
            message = "client.cfg восстановлен из последней резервной копии.";
            return true;
        }
        message = "Резервных копий client.cfg не найдено.";
        return false;
    }

    public static bool RestoreLatestKeysCfg(string rustPath, out string message)
    {
        var path = KeysCfg(rustPath);
        if (BackupService.RestoreLatest("keys.cfg", path, "RustConfig"))
        {
            message = "keys.cfg восстановлен из последней резервной копии.";
            return true;
        }
        message = "Резервных копий keys.cfg не найдено.";
        return false;
    }
}
