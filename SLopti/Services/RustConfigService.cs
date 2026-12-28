namespace SLopti.Services;

using SLopti.Core;

/// <summary>Управление client.cfg / keys.cfg Rust. Сохраняет личные бинды пользователя.</summary>
public static class RustConfigService
{
    public sealed class ParsedConf
    {
        public List<string> Lines = new();
        public List<(int index, string key, string value)> Keys = new();
    }

    public static ParsedConf Parse(string text)
    {
        var p = new ParsedConf();
        var lines = text.Split(new[] { "\r\n", "\n" }, StringSplitOptions.None);
        foreach (var raw in lines)
        {
            p.Lines.Add(raw);
            var t = raw.TrimStart();
            if (t.StartsWith("//") || string.IsNullOrWhiteSpace(t)) continue;
            var parts = SplitKeyValue(t);
            if (parts.Count >= 2) p.Keys.Add((p.Lines.Count - 1, parts[0], parts[1]));
        }
        return p;
    }

    private static List<string> SplitKeyValue(string t)
    {
        // ключ = первый токен (до пробела или первой кавычки), значение = остаток с удалением кавычек
        int i = 0;
        var sb = new System.Text.StringBuilder();
        while (i < t.Length && t[i] != ' ' && t[i] != '\t' && t[i] != '"') { sb.Append(t[i]); i++; }
        if (sb.Length == 0) return new List<string>();
        var key = sb.ToString();
        var rest = t.Substring(i).Trim();
        // значение в кавычках
        if (rest.StartsWith("\"") && rest.EndsWith("\"") && rest.Length >= 2)
            rest = rest.Substring(1, rest.Length - 2);
        else
            rest = rest.Trim();
        return new List<string> { key, rest };
    }

    /// <summary>Записывает значения клавиш в конфиг (сохраняя все остальное).</summary>
    public static string Merge(ParsedConf parsed, IReadOnlyDictionary<string, string> updates)
    {
        var lines = new List<string>(parsed.Lines);
        var used = new HashSet<int>();
        foreach (var kv in updates)
        {
            var key = kv.Key;
            var value = kv.Value;
            int idx = -1;
            foreach (var k in parsed.Keys)
                if (string.Equals(k.key, key, StringComparison.OrdinalIgnoreCase)) { idx = k.index; break; }
            var newLine = $"{key} \"{value}\"";
            if (idx >= 0) { lines[idx] = newLine; used.Add(idx); }
            else lines.Add(newLine);
        }
        _ = used;
        return string.Join("\r\n", lines);
    }

    /// <summary>Записывает бинды в keys.cfg (ключ = bind "клавиша").</summary>
    public static string MergeBinds(string text, IReadOnlyDictionary<string, string> binds)
    {
        var lines = text.Split(new[] { "\r\n", "\n" }, StringSplitOptions.None).ToList();
        var used = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        for (int i = 0; i < lines.Count; i++)
        {
            var t = lines[i].TrimStart();
            if (!t.StartsWith("bind", StringComparison.OrdinalIgnoreCase)) continue;
            var parts = SplitBind(t);
            if (parts == null || parts.Count < 2) continue;
            if (binds.TryGetValue(parts[0], out var newValue))
            {
                lines[i] = $"bind \"{parts[0]}\" \"{newValue}\"";
                used.Add(parts[0]);
            }
        }
        foreach (var kv in binds)
        {
            if (used.Contains(kv.Key)) continue;
            lines.Add($"bind \"{kv.Key}\" \"{kv.Value}\"");
        }
        return string.Join("\r\n", lines);
    }

    private static List<string> SplitBind(string line)
    {
        // bind "f1" "значение"
        if (!line.StartsWith("bind", StringComparison.OrdinalIgnoreCase)) return null;
        int i = 4;
        while (i < line.Length && (line[i] == ' ' || line[i] == '\t')) i++;
        if (i >= line.Length || line[i] != '"') return null;
        int start = i + 1;
        int end = line.IndexOf('"', start);
        if (end < 0) return null;
        var key = line.Substring(start, end - start);
        return new List<string> { key, line.Substring(end + 1).Trim() };
    }

    public static List<string> ReadBinds(string keysText)
    {
        var result = new List<string>();
        foreach (var raw in keysText.Split(new[] { "\r\n", "\n" }, StringSplitOptions.None))
        {
            var t = raw.TrimStart();
            if (t.StartsWith("bind", StringComparison.OrdinalIgnoreCase)) result.Add(raw.Trim());
        }
        return result;
    }

    // ---------- Пресеты конфигуратора ----------
    public static Dictionary<string, string> GetPreset(string presetId, int ramGb, int maxThreads)
    {
        int buffer = ramGb >= 32 ? 4096 : ramGb >= 16 ? 2048 : 1024;
        return presetId switch
        {
            "balance" => new Dictionary<string, string>
            {
                ["graphics.quality"] = "2",
                ["gc.buffer"] = buffer.ToString(),
                ["gc.interval"] = "120",
                ["global.maxthreads"] = Math.Min(maxThreads, 4).ToString(),
                ["effects.maxgibs"] = "0",
                ["graphics.shadowdistance"] = "50",
                ["water.quality"] = "0",
                ["tree.quality"] = "25",
                ["mesh.quality"] = "100",
                ["physics.steps"] = "60"
            },
            "maxfps" => new Dictionary<string, string>
            {
                ["graphics.quality"] = "0",
                ["gc.buffer"] = buffer.ToString(),
                ["gc.interval"] = "120",
                ["global.maxthreads"] = maxThreads.ToString(),
                ["effects.maxgibs"] = "0",
                ["graphics.shadowdistance"] = "0",
                ["water.quality"] = "0",
                ["tree.quality"] = "0",
                ["mesh.quality"] = "100",
                ["physics.steps"] = "60"
            },
            _ => new Dictionary<string, string> // clean
            {
                ["graphics.quality"] = "2",
                ["gc.buffer"] = buffer.ToString(),
                ["gc.interval"] = "120",
                ["global.maxthreads"] = maxThreads.ToString(),
                ["effects.maxgibs"] = "0",
                ["graphics.shadowdistance"] = "150",
                ["water.quality"] = "1",
                ["tree.quality"] = "100",
                ["mesh.quality"] = "100",
                ["physics.steps"] = "60"
            }
        };
    }

    /// <summary>PvP-бинды (безопасные, без макросов и авторытья).</summary>
    public static IReadOnlyDictionary<string, string> GetPvpBinds()
    {
        return new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["f1"] = "inventory.toggle; inventory.togglecrafting",
            ["f2"] = "chat.toggle",
            ["f3"] = "inventory.togglecrafting"
        };
    }
}
