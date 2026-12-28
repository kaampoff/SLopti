namespace SLopti.Core;

using System.Windows;

/// <summary>Движок сменных тем: подменяет ResourceDictionary без перезапуска приложения.</summary>
public static class ThemeManager
{
    public sealed record ThemeDef(string Id, string Name, string AccentHex, string BgHex, string SurfaceHex);

    public static readonly ThemeDef[] Themes =
    {
        new("ObsidianRust",    "Obsidian Rust",    "#D95338", "#09090B", "#111114"),
        new("PureOLED",        "Pure OLED",        "#F4F4F5", "#000000", "#0A0A0B"),
        new("CarbonEmerald",   "Carbon Emerald",   "#10B981", "#0A0D0C", "#101513"),
        new("MidnightCobalt",  "Midnight Cobalt",  "#3B82F6", "#080B12", "#0F1420"),
        new("StealthAmber",    "Stealth Amber",    "#D97706", "#0C0A09", "#141110"),
        new("MonochromeSlate", "Monochrome Slate", "#94A3B8", "#0F1115", "#15181D"),
    };

    private static ResourceDictionary _appResources;
    private static ResourceDictionary _themeDict;
    private static ResourceDictionary _stylesDict;

    public static string CurrentId { get; private set; } = "ObsidianRust";
    public static ThemeDef Current => Themes.FirstOrDefault(t => t.Id == CurrentId) ?? Themes[0];
    public static event Action ThemeChanged;

    public static void Init(ResourceDictionary appResources, string themeId)
    {
        _appResources = appResources;
        _appResources.MergedDictionaries.Clear();
        _stylesDict = new ResourceDictionary { Source = new Uri("pack://application:,,,/SLopti;component/Styles.xaml", UriKind.Absolute) };
        _appResources.MergedDictionaries.Add(_stylesDict);
        Apply(themeId);
    }

    public static void Apply(string themeId)
    {
        var def = Themes.FirstOrDefault(t => t.Id == themeId) ?? Themes[0];
        var dict = new ResourceDictionary
        {
            Source = new Uri($"pack://application:,,,/SLopti;component/Themes/{def.Id}.xaml", UriKind.Absolute)
        };
        if (_themeDict != null)
        {
            int idx = _appResources.MergedDictionaries.IndexOf(_themeDict);
            if (idx >= 0) _appResources.MergedDictionaries[idx] = dict;
            else _appResources.MergedDictionaries.Add(dict);
        }
        else
        {
            _appResources.MergedDictionaries.Add(dict);
        }
        _themeDict = dict;
        CurrentId = def.Id;
        ThemeChanged?.Invoke();
    }
}
