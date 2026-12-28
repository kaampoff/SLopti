namespace SLopti.Core;

/// <summary>Автоматическое резервное копирование файлов перед любыми изменениями.</summary>
public static class BackupService
{
    /// <summary>Копирует файл в папку резервных копий (Backups\&lt;категория&gt;\&lt;время&gt;_&lt;имя&gt;).</summary>
    public static string BackupFile(string sourcePath, string category)
    {
        try
        {
            if (!File.Exists(sourcePath)) return null;
            var dir = Path.Combine(SettingsStore.BackupsDir, category);
            Directory.CreateDirectory(dir);
            var stamp = DateTime.Now.ToString("yyyyMMdd-HHmmss-fff");
            var dest = Path.Combine(dir, stamp + "_" + Path.GetFileName(sourcePath));
            File.Copy(sourcePath, dest, true);
            var info = Path.Combine(dir, stamp + "_" + Path.GetFileName(sourcePath) + ".source.txt");
            File.WriteAllText(info, sourcePath);
            return dest;
        }
        catch
        {
            return null;
        }
    }

    /// <summary>Сохраняет текстовое содержимое как резервную копию (для файлов, которые ещё не существуют).</summary>
    public static string BackupContent(string originalPath, string content, string category)
    {
        try
        {
            var dir = Path.Combine(SettingsStore.BackupsDir, category);
            Directory.CreateDirectory(dir);
            var stamp = DateTime.Now.ToString("yyyyMMdd-HHmmss-fff");
            var dest = Path.Combine(dir, stamp + "_" + Path.GetFileName(originalPath));
            File.WriteAllText(dest, content ?? "");
            File.WriteAllText(dest + ".source.txt", originalPath);
            return dest;
        }
        catch
        {
            return null;
        }
    }

    /// <summary>Возвращает список резервных копий файла по имени (самые свежие первыми).</summary>
    public static List<string> ListBackups(string fileName, string category)
    {
        var dir = Path.Combine(SettingsStore.BackupsDir, category);
        if (!Directory.Exists(dir)) return new List<string>();
        return Directory.GetFiles(dir, "*_" + fileName)
            .OrderByDescending(f => f, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    /// <summary>Восстанавливает самую свежую копию файла.</summary>
    public static bool RestoreLatest(string fileName, string targetPath, string category)
    {
        var list = ListBackups(fileName, category);
        if (list.Count == 0) return false;
        try
        {
            var dir = Path.GetDirectoryName(targetPath);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            File.Copy(list[0], targetPath, true);
            return true;
        }
        catch
        {
            return false;
        }
    }
}
