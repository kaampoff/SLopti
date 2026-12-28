namespace SLopti.Setup;

using System.Reflection;

/// <summary>Версия установщика читается из сборки (Version в SLopti.Setup.csproj).</summary>
public static class SetupInfo
{
    public static string Version { get; } = Build();

    private static string Build()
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
}
