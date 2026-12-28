namespace SLopti.Services;

using SLopti.Core;

/// <summary>Генерация, аудит и запись параметров запуска Rust в localconfig.vdf.</summary>
public static class LaunchOptionsService
{
    public const string RustAppId = "252490";

    /// <summary>Подбор gc.buffer: 1024 для ≤8 ГБ, 2048 для 16 ГБ, 4096 для ≥32 ГБ.</summary>
    public static int BufferForRam(double ramGb)
    {
        if (ramGb <= 8.5) return 1024;
        if (ramGb <= 16.5) return 2048;
        return 4096;
    }

    /// <summary>Формирует чистую строку параметров запуска под железо.</summary>
    public static string Build(int physicalCores, int logicalThreads, double ramGb, bool high, bool nolog, int? manualCores = null, int? manualThreads = null)
    {
        int cores = Math.Max(1, manualCores ?? physicalCores);
        int threads = Math.Max(cores, manualThreads ?? logicalThreads);
        var parts = new List<string>();
        if (high) parts.Add("-high");
        parts.Add($"-cpuCount={cores}");
        parts.Add($"-exThreads={threads}");
        parts.Add($"-gc.buffer {BufferForRam(ramGb)}");
        if (nolog) parts.Add("-nolog");
        return string.Join(" ", parts);
    }

    /// <summary>Аудит параметров запуска: возвращает список найденных проблем.</summary>
    public static List<string> Audit(string options)
    {
        var issues = new List<string>();
        if (string.IsNullOrWhiteSpace(options)) return issues;
        var o = " " + options + " ";
        var lower = o.ToLowerInvariant();

        if (lower.Contains("-force-feature-level-11-0") || lower.Contains("-force-feature-level-10-0") || lower.Contains("-force-feature-level-9-3"))
            issues.Add("устаревший флаг -force-feature-level-* (ломает рендер и снижает FPS)");
        if (lower.Contains("-no-singlethreaded"))
            issues.Add("флаг -no-singlethreaded (устарел, вызывает фризы)");
        int quotes = options.Count(c => c == '"');
        if (quotes % 2 != 0)
            issues.Add("непарные кавычки в строке параметров");
        if (lower.Contains("-gc.buffer"))
        {
            var m = System.Text.RegularExpressions.Regex.Match(lower, @"-gc\.buffer[ =]+(\d+)");
            if (!m.Success) issues.Add("-gc.buffer указан без значения");
            else
            {
                int v = int.Parse(m.Groups[1].Value);
                if (v != 1024 && v != 2048 && v != 4096) issues.Add($"-gc.buffer {v} - не рекомендуется (используйте 1024 / 2048 / 4096)");
            }
        }
        if (lower.Contains("-maxmem")) issues.Add("флаг -maxmem устарел и не используется движком");
        return issues;
    }

    /// <summary>Читает текущие LaunchOptions для Rust (appid 252490).</summary>
    public static string ReadLaunchOptions(string localConfigPath)
    {
        if (string.IsNullOrEmpty(localConfigPath) || !File.Exists(localConfigPath)) return "";
        try
        {
            var lines = File.ReadAllLines(localConfigPath);
            var range = FindAppBlock(lines);
            if (range == null) return "";
            for (int i = range.Value.start; i <= range.Value.end; i++)
            {
                var t = lines[i].TrimStart();
                if (t.StartsWith("\"LaunchOptions\"", StringComparison.OrdinalIgnoreCase))
                {
                    var parts = SplitQuotedLine(t);
                    return parts.Count >= 2 ? parts[1] : "";
                }
            }
            return "";
        }
        catch
        {
            return "";
        }
    }

    /// <summary>Записывает LaunchOptions в localconfig.vdf (с автоматическим бэкапом localconfig.vdf.backup).</summary>
    public static (bool ok, string message) WriteLaunchOptions(string localConfigPath, string launchOptions)
    {
        if (string.IsNullOrEmpty(localConfigPath) || !File.Exists(localConfigPath))
            return (false, "Файл localconfig.vdf не найден.");
        try
        {
            var text = File.ReadAllText(localConfigPath);
            var newline = text.Contains("\r\n") ? "\r\n" : "\n";
            var lines = new List<string>(text.Split(new[] { "\r\n", "\n" }, StringSplitOptions.None));

            // Резервная копия рядом с оригиналом и в папке SLopti
            var backup = localConfigPath + ".backup";
            try { File.Copy(localConfigPath, backup, true); } catch { }
            BackupService.BackupFile(localConfigPath, "Steam");

            var range = FindAppBlock(lines);
            string escaped = launchOptions.Replace("\\", "\\\\").Replace("\"", "\\\"");
            bool written = false;

            if (range == null)
            {
                // Блок приложения отсутствует - вставляем перед закрытием блока "apps"
                int appsOpen = FindBlockOpen(lines, "\"apps\"", 0, lines.Count - 1);
                if (appsOpen < 0) return (false, "Не найден раздел \"apps\" в localconfig.vdf.");
                int appsClose = FindBlockClose(lines, appsOpen);
                if (appsClose < 0) return (false, "Не удалось разобрать структуру localconfig.vdf.");
                string indent = GetIndent(lines[appsClose]) + "\t";
                var block = new List<string>
                {
                    indent + "\"" + RustAppId + "\"",
                    indent + "{",
                    indent + "\t\"LaunchOptions\"\t\t\"" + escaped + "\"",
                    indent + "}"
                };
                lines.InsertRange(appsClose, block);
                written = true;
            }
            else
            {
                int existing = -1;
                for (int i = range.Value.start; i <= range.Value.end; i++)
                {
                    if (lines[i].TrimStart().StartsWith("\"LaunchOptions\"", StringComparison.OrdinalIgnoreCase)) { existing = i; break; }
                }
                string indent = lines[range.Value.start].TrimStart().Length >= 0 ? GetIndent(lines[existing >= 0 ? existing : range.Value.start]) : "";
                if (existing < 0) indent = GetIndent(lines[range.Value.end]) + "\t";
                var newLine = indent + "\"LaunchOptions\"\t\t\"" + escaped + "\"";
                if (existing >= 0) lines[existing] = newLine;
                else lines.Insert(range.Value.end, newLine);
                written = true;
            }

            if (!written) return (false, "Не удалось обновить параметры запуска.");
            File.WriteAllText(localConfigPath, string.Join(newline, lines), new System.Text.UTF8Encoding(false));
            return (true, "Параметры запуска записаны в localconfig.vdf. Резервная копия: localconfig.vdf.backup");
        }
        catch (Exception ex)
        {
            return (false, "Ошибка записи: " + ex.Message);
        }
    }

    /// <summary>Ищет диапазон строк блока "252490" внутри раздела "apps". Возвращает индексы внутренних строк (без открывающей/закрывающей скобок).</summary>
    private static (int start, int end)? FindAppBlock(IList<string> lines)
    {
        int appsLine = FindBlockOpen(lines, "\"apps\"", 0, lines.Count - 1);
        if (appsLine < 0) return null;
        int appsClose = FindBlockClose(lines, appsLine);
        if (appsClose < 0) return null;

        for (int i = appsLine; i < appsClose; i++)
        {
            var t = lines[i].Trim();
            if (t.StartsWith("\"" + RustAppId + "\"", StringComparison.Ordinal))
            {
                int open = FindBlockOpen(lines, null, i, appsClose);
                if (open < 0) continue;
                int close = FindBlockClose(lines, open);
                if (close < 0) continue;
                return (open + 1, close - 1);
            }
        }
        return null;
    }

    /// <summary>Ищет строку открытия блока: с ключом key (если задан) на той же строке или со скобкой на следующей строке. Возвращает индекс строки со скобкой "{".</summary>
    private static int FindBlockOpen(IList<string> lines, string key, int from, int to)
    {
        for (int i = from; i <= to; i++)
        {
            var t = lines[i].Trim();
            bool match = key == null || t.StartsWith(key, StringComparison.OrdinalIgnoreCase);
            if (!match) continue;
            // Скобка на той же строке
            if (t.EndsWith("{")) return i;
            // Скобка на следующей строке
            int j = i + 1;
            while (j <= to && string.IsNullOrWhiteSpace(lines[j])) j++;
            if (j <= to && lines[j].Trim() == "{") return j;
        }
        return -1;
    }

    /// <summary>Ищет парную закрывающую скобку для открывающей строки openLine (считая глубину).</summary>
    private static int FindBlockClose(IList<string> lines, int openLine)
    {
        int depth = 0;
        bool started = false;
        for (int i = openLine; i < lines.Count; i++)
        {
            foreach (char c in lines[i])
            {
                if (c == '{') { depth++; started = true; }
                else if (c == '}') { depth--; if (started && depth <= 0) return i; }
            }
        }
        return -1;
    }

    private static string GetIndent(string line)
    {
        int n = 0;
        while (n < line.Length && (line[n] == '\t' || line[n] == ' ')) n++;
        return line.Substring(0, n);
    }

    private static List<string> SplitQuotedLine(string line)
    {
        var parts = new List<string>();
        int i = 0;
        while (i < line.Length)
        {
            if (line[i] == '"')
            {
                var sb = new System.Text.StringBuilder();
                i++;
                while (i < line.Length)
                {
                    if (line[i] == '\\' && i + 1 < line.Length) { sb.Append(line[i + 1]); i += 2; continue; }
                    if (line[i] == '"') { i++; break; }
                    sb.Append(line[i]); i++;
                }
                parts.Add(sb.ToString());
            }
            else i++;
        }
        return parts;
    }
}
