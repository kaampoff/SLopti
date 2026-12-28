namespace SLopti.Core;

using System.Text.Json;
using System.Text.Json.Serialization;

/// <summary>Модель настроек приложения (хранится в %LocalAppData%\SLopti\settings.json).</summary>
public class AppSettings
{
    public string Theme { get; set; } = "ObsidianRust";
    public string InstallDir { get; set; } = "";
    public bool AutoRestoreOnRustClose { get; set; } = true;
    public string NativeWidth { get; set; } = "";
    public string NativeHeight { get; set; } = "";
    public string NativeHz { get; set; } = "";
    public bool CrosshairEnabled { get; set; }
    public string CrosshairCurrent { get; set; } = "";
    public List<CrosshairPreset> CrosshairPresets { get; set; } = new();
    public List<CameraEntry> CustomCameras { get; set; } = new();
    public string CrosshairColor { get; set; } = "#FFFFFFFF";
    public string RustPath { get; set; } = "";
    public bool RamAutoClean { get; set; }
    public List<CustomBindEntry> CustomBinds { get; set; } = new();
    // Глобальные горячие клавиши: модификаторы (Win32 MOD_ALT=1, MOD_CONTROL=2, MOD_SHIFT=4, MOD_WIN=8) и виртуальный код клавиши
    public int HotkeyOverlayMods { get; set; } = 0;
    public int HotkeyOverlayKey { get; set; } = 0x77;     // F8
    public int HotkeyRestoreMods { get; set; } = 3;      // Ctrl+Alt
    public int HotkeyRestoreKey { get; set; } = 0x76;    // F7
}

public class CustomBindEntry
{
    public string Key { get; set; } = "";
    public string Command { get; set; } = "";
}

public class CrosshairPreset
{
    public string Name { get; set; } = "Пресет";
    public string Code { get; set; } = "";
}

public class CameraEntry
{
    public string Name { get; set; } = "";
    public string Code { get; set; } = "";
    public string Location { get; set; } = "";
}

/// <summary>Хранилище настроек и путей SLopti.</summary>
public static class SettingsStore
{
    public static string DataDir => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "SLopti");
    public static string BackupsDir => Path.Combine(DataDir, "Backups");
    public static string SettingsFile => Path.Combine(DataDir, "settings.json");

    private static readonly JsonSerializerOptions JsonOpts = new()
    {
        WriteIndented = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.Never,
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    public static AppSettings Load()
    {
        try
        {
            if (File.Exists(SettingsFile))
            {
                var json = File.ReadAllText(SettingsFile);
                var s = JsonSerializer.Deserialize<AppSettings>(json, JsonOpts);
                if (s != null) return s;
            }
        }
        catch
        {
            // повреждённый файл настроек - начинаем с чистой конфигурации
        }
        return new AppSettings();
    }

    public static void Save(AppSettings settings)
    {
        try
        {
            Directory.CreateDirectory(DataDir);
            File.WriteAllText(SettingsFile, JsonSerializer.Serialize(settings, JsonOpts));
        }
        catch
        {
            // не критично: настройки перезапишутся при следующем сохранении
        }
    }
}
