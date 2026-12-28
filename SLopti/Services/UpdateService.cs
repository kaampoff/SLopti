namespace SLopti.Services;

using System.IO;
using System.Net.Http;
using System.Text.Json;
using SLopti.Core;

public sealed class ReleaseAsset
{
    public string Name { get; set; } = "";
    public string Url { get; set; } = "";
    public long Size { get; set; }
}

public sealed class ReleaseInfo
{
    public string Tag { get; set; } = "";
    public string Version { get; set; } = "";
    public string Notes { get; set; } = "";
    public string HtmlUrl { get; set; } = "";
    public List<ReleaseAsset> Assets { get; set; } = new();
}

/// <summary>Автообновление через GitHub Releases репозитория kaampoff/SLopti.</summary>
public static class UpdateService
{
    public const string InstallerAssetName = "SLopti-Setup.exe";
    public const string UserAgent = "SLopti-Updater";
    public const long MinInstallerBytes = 1024 * 1024; // 1 МБ

    /// <summary>Путь, куда скачивается установщик обновления.</summary>
    public static string UpdateInstallerPath => Path.Combine(Path.GetTempPath(), "SLopti-Setup-Update.exe");

    /// <summary>Разбирает tag_name вида "v1.1.0" в System.Version. Возвращает null, если тег не похож на версию.</summary>
    public static Version ParseTagVersion(string tag)
    {
        if (string.IsNullOrWhiteSpace(tag)) return null;
        var t = tag.Trim();
        if (t.StartsWith("v", StringComparison.OrdinalIgnoreCase)) t = t.Substring(1);
        int cut = t.IndexOfAny(new[] { '-', '+', ' ' });
        if (cut > 0) t = t.Substring(0, cut);
        return Version.TryParse(t, out var v) ? v : null;
    }

    /// <summary>Версия сборки в нормализованном виде (4 компонента).</summary>
    public static Version CurrentVersion
    {
        get
        {
            var v = System.Reflection.Assembly.GetExecutingAssembly().GetName().Version ?? new Version(0, 0, 0, 0);
            return new Version(v.Major, v.Minor, Math.Max(v.Build, 0), Math.Max(v.Revision, 0));
        }
    }

    public static bool IsNewer(ReleaseInfo release)
    {
        var latest = ParseTagVersion(release?.Tag);
        if (latest == null) return false;
        var l = new Version(latest.Major, latest.Minor, Math.Max(latest.Build, 0), Math.Max(latest.Revision, 0));
        return l > CurrentVersion;
    }

    /// <summary>Запрашивает последний релиз с GitHub API. Таймаут 8 секунд, User-Agent: SLopti-Updater.</summary>
    public static async Task<(ReleaseInfo release, string error)> GetLatestAsync(CancellationToken ct = default)
    {
        try
        {
            using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(8) };
            http.DefaultRequestHeaders.UserAgent.ParseAdd(UserAgent);
            http.DefaultRequestHeaders.Accept.ParseAdd("application/vnd.github+json");

            using var resp = await http.GetAsync(AppInfo.LatestReleaseApi, ct).ConfigureAwait(false);
            if (!resp.IsSuccessStatusCode)
                return (null, $"GitHub ответил кодом {(int)resp.StatusCode}");

            var json = await resp.Content.ReadAsStringAsync(ct).ConfigureAwait(false);
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;

            string tag = root.TryGetProperty("tag_name", out var tagEl) ? (tagEl.GetString() ?? "") : "";
            var parsed = ParseTagVersion(tag);
            if (parsed == null) return (null, "Не удалось разобрать версию релиза");

            var info = new ReleaseInfo
            {
                Tag = tag,
                Version = parsed.ToString(),
                Notes = root.TryGetProperty("body", out var bodyEl) ? (bodyEl.GetString() ?? "") : "",
                HtmlUrl = root.TryGetProperty("html_url", out var htmlEl) ? (htmlEl.GetString() ?? "") : ""
            };

            if (root.TryGetProperty("assets", out var assetsEl) && assetsEl.ValueKind == JsonValueKind.Array)
            {
                foreach (var a in assetsEl.EnumerateArray())
                {
                    info.Assets.Add(new ReleaseAsset
                    {
                        Name = a.TryGetProperty("name", out var n) ? (n.GetString() ?? "") : "",
                        Url = a.TryGetProperty("browser_download_url", out var u) ? (u.GetString() ?? "") : "",
                        Size = a.TryGetProperty("size", out var s) && s.TryGetInt64(out var sz) ? sz : 0
                    });
                }
            }
            return (info, null);
        }
        catch (Exception ex)
        {
            return (null, "Нет соединения с GitHub: " + ex.Message);
        }
    }

    /// <summary>URL установщика из assets релиза или запасная прямая ссылка.</summary>
    public static string GetInstallerUrl(ReleaseInfo release)
    {
        var asset = release?.Assets?.FirstOrDefault(a =>
            string.Equals(a.Name, InstallerAssetName, StringComparison.OrdinalIgnoreCase) && !string.IsNullOrWhiteSpace(a.Url));
        return asset?.Url ?? AppInfo.DownloadUrl;
    }

    /// <summary>Скачивает установщик обновления с отчётом о прогрессе (получено / всего байт).</summary>
    public static async Task DownloadInstallerAsync(ReleaseInfo release, string destinationPath, IProgress<(long received, long total)> progress, CancellationToken ct = default)
    {
        try { if (File.Exists(destinationPath)) File.Delete(destinationPath); } catch { }

        string url = GetInstallerUrl(release);
        using var http = new HttpClient { Timeout = TimeSpan.FromMinutes(15) };
        http.DefaultRequestHeaders.UserAgent.ParseAdd(UserAgent);

        using var resp = await http.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, ct).ConfigureAwait(false);
        resp.EnsureSuccessStatusCode();

        long total = resp.Content.Headers.ContentLength ?? 0;
        if (total <= 0)
        {
            var asset = release?.Assets?.FirstOrDefault(a => string.Equals(a.Name, InstallerAssetName, StringComparison.OrdinalIgnoreCase));
            if (asset != null) total = asset.Size;
        }

        await using var src = await resp.Content.ReadAsStreamAsync(ct).ConfigureAwait(false);
        await using var dst = new FileStream(destinationPath, FileMode.Create, FileAccess.Write, FileShare.None, 81920, useAsync: true);

        var buffer = new byte[81920];
        long received = 0;
        int read;
        progress?.Report((0, total));
        while ((read = await src.ReadAsync(buffer, 0, buffer.Length, ct).ConfigureAwait(false)) > 0)
        {
            await dst.WriteAsync(buffer, 0, read, ct).ConfigureAwait(false);
            received += read;
            progress?.Report((received, total));
        }
        await dst.FlushAsync(ct).ConfigureAwait(false);
    }
}
