namespace SLopti.Services;

using SLopti.Core;

/// <summary>Растяжение экрана через WinAPI (EnumDisplaySettings / ChangeDisplaySettingsEx).</summary>
public static class DisplayService
{
    public sealed class Mode
    {
        public int Index;
        public int Width;
        public int Height;
        public int Hz;
        public int BitsPerPel;
        public bool IsCurrent;
    }

    public static List<Mode> GetModes()
    {
        var modes = new List<Mode>();
        try
        {
            int i = 0;
            while (true)
            {
                var dm = new NativeMethods.DEVMODE();
                dm.dmSize = (short)System.Runtime.InteropServices.Marshal.SizeOf<NativeMethods.DEVMODE>();
                if (!NativeMethods.EnumDisplaySettingsA(null, i, ref dm)) break;
                modes.Add(new Mode
                {
                    Index = i,
                    Width = dm.dmPelsWidth,
                    Height = dm.dmPelsHeight,
                    Hz = dm.dmDisplayFrequency,
                    BitsPerPel = dm.dmBitsPerPel
                });
                i++;
                if (i > 256) break;
            }
        }
        catch { }
        return modes;
    }

    public static Mode GetCurrent()
    {
        var dm = new NativeMethods.DEVMODE
        {
            dmSize = (short)System.Runtime.InteropServices.Marshal.SizeOf<NativeMethods.DEVMODE>()
        };
        try
        {
            if (NativeMethods.EnumDisplaySettingsA(null, NativeMethods.ENUM_CURRENT_SETTINGS, ref dm))
            {
                return new Mode { Width = dm.dmPelsWidth, Height = dm.dmPelsHeight, Hz = dm.dmDisplayFrequency, BitsPerPel = dm.dmBitsPerPel };
            }
        }
        catch { }
        return new Mode { Width = 0, Height = 0, Hz = 0 };
    }

    /// <summary>Подбор подходящего режима: точное совпадение W/H (hz = 0 — максимальное).</summary>
    public static Mode FindMode(int width, int height, int hz)
    {
        var modes = GetModes();
        var bySize = modes.Where(m => m.Width == width && m.Height == height).ToList();
        if (bySize.Count == 0) return null;
        if (hz <= 0) return bySize.OrderByDescending(m => m.Hz).First();
        var exact = bySize.FirstOrDefault(m => m.Hz == hz);
        return exact ?? bySize.OrderBy(m => Math.Abs(m.Hz - hz)).First();
    }

    /// <summary>Применяет режим. Возвращает (ok, сообщение).</summary>
    public static (bool ok, string message, int? hzApplied) ApplyMode(Mode mode)
    {
        try
        {
            var dm = new NativeMethods.DEVMODE
            {
                dmSize = (short)System.Runtime.InteropServices.Marshal.SizeOf<NativeMethods.DEVMODE>()
            };
            if (!NativeMethods.EnumDisplaySettingsA(null, mode.Index, ref dm))
            {
                // индекс невалиден — берём через текущий режим и меняем поля
                if (!NativeMethods.EnumDisplaySettingsA(null, NativeMethods.ENUM_CURRENT_SETTINGS, ref dm))
                    return (false, "Не удалось прочитать текущий режим экрана.", null);
                dm.dmPelsWidth = mode.Width;
                dm.dmPelsHeight = mode.Height;
                dm.dmDisplayFrequency = mode.Hz;
                dm.dmFields = 0x00040000 | 0x00080000 | 0x00010000 | 0x00050000; // DM_PELSWIDTH|HEIGHT|FREQUENCY|?
            }
            dm.dmFields = 0x00040000 | 0x00080000 | 0x00010000; // DM_PELSWIDTH | DM_PELSHEIGHT | DM_DISPLAYFREQUENCY
            dm.dmPelsWidth = mode.Width;
            dm.dmPelsHeight = mode.Height;
            dm.dmDisplayFrequency = mode.Hz;
            dm.dmSize = (short)System.Runtime.InteropServices.Marshal.SizeOf<NativeMethods.DEVMODE>();

            int res = NativeMethods.ChangeDisplaySettingsExA(null, ref dm, IntPtr.Zero, NativeMethods.CDS_UPDATEREGISTRY, IntPtr.Zero);
            return res == NativeMethods.DISP_CHANGE_SUCCESSFUL || res == NativeMethods.DISP_CHANGE_RESTART
                ? (true, $"Разрешение изменено: {mode.Width}×{mode.Height} @ {mode.Hz} Гц", mode.Hz)
                : (false, $"Не удалось применить режим (код {res}). Система может потребовать перезапуска.", null);
        }
        catch (Exception ex)
        {
            return (false, "Ошибка: " + ex.Message, null);
        }
    }

    /// <summary>Проверяет, поддерживается ли режим без применения (CDS_TEST).</summary>
    public static (bool supported, int code) TestMode(Mode mode)
    {
        try
        {
            var dm = new NativeMethods.DEVMODE
            {
                dmSize = (short)System.Runtime.InteropServices.Marshal.SizeOf<NativeMethods.DEVMODE>()
            };
            if (!NativeMethods.EnumDisplaySettingsA(null, mode.Index, ref dm))
            {
                if (!NativeMethods.EnumDisplaySettingsA(null, NativeMethods.ENUM_CURRENT_SETTINGS, ref dm))
                    return (false, -1);
                dm.dmPelsWidth = mode.Width;
                dm.dmPelsHeight = mode.Height;
                dm.dmDisplayFrequency = mode.Hz;
                dm.dmFields = 0x00040000 | 0x00080000 | 0x00010000;
            }
            int res = NativeMethods.ChangeDisplaySettingsExA(null, ref dm, IntPtr.Zero, NativeMethods.CDS_TEST, IntPtr.Zero);
            return (res == NativeMethods.DISP_CHANGE_SUCCESSFUL, res);
        }
        catch
        {
            return (false, -1);
        }
    }
}

// CDS_TEST и DM_* константы DM_PELSWIDTH/HEIGHT/FREQUENCY
internal static class DsmConstants
{
}
