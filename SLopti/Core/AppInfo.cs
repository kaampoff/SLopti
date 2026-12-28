namespace SLopti.Core;

using System.Reflection;

/// <summary>Метаданные продукта SLopti. Версия читается из сборки (Version в SLopti.csproj).</summary>
public static class AppInfo
{
    public const string Name = "SLopti";
    public const string Owner = "kaampoff";
    public const string RepoUrl = "https://github.com/kaampoff/SLopti";
    public const string SiteUrl = "https://kaampoff.github.io/SLopti/";
    public const string DownloadUrl = "https://github.com/kaampoff/SLopti/releases/latest/download/SLopti-Setup.exe";
    public const string LatestReleaseApi = "https://api.github.com/repos/kaampoff/SLopti/releases/latest";
    public const string WebRaidCalculatorUrl = "https://rustexplore.com";
    public const string WebGeneticsCalculatorUrl = "https://rustbreeder.com/";

    /// <summary>Текущая версия сборки, например "1.0.0".</summary>
    public static string Version { get; } = BuildVersion();

    private static string BuildVersion()
    {
        try
        {
            var v = Assembly.GetExecutingAssembly().GetName().Version;
            if (v == null) return "0.0.0";
            int build = Math.Max(v.Build, 0);
            int revision = Math.Max(v.Revision, 0);
            return revision > 0 ? $"{v.Major}.{v.Minor}.{build}.{revision}" : $"{v.Major}.{v.Minor}.{build}";
        }
        catch
        {
            return "0.0.0";
        }
    }

    // В single-file публикации Environment.ProcessPath всегда указывает на реальный .exe
    public static string ExePath => Environment.ProcessPath ?? Path.Combine(AppContext.BaseDirectory, "SLopti.exe");
}
