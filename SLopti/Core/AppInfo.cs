namespace SLopti.Core;

/// <summary>Метаданные продукта SLopti.</summary>
public static class AppInfo
{
    public const string Name = "SLopti";
    public const string Version = "1.0.0";
    public const string Owner = "kaampoff";
    public const string RepoUrl = "https://github.com/kaampoff/SLopti";
    public const string SiteUrl = "https://kaampoff.github.io/SLopti/";
    public const string DownloadUrl = "https://github.com/kaampoff/SLopti/releases/latest/download/SLopti-Setup.exe";

    // В single-file публикации Environment.ProcessPath всегда указывает на реальный .exe
    public static string ExePath => Environment.ProcessPath ?? Path.Combine(AppContext.BaseDirectory, "SLopti.exe");
}
