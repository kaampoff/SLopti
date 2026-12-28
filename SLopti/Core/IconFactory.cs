namespace SLopti.Core;

using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

/// <summary>Минималистичные векторные иконки толщиной 1.5px (без эмодзи).</summary>
public static class IconFactory
{
    /// <summary>Геометрия иконок в координатах 24×24 (stroke-based).</summary>
    private static readonly Dictionary<string, string> Data = new()
    {
        ["logo"] = "M12 2 L20 5 V11 C20 16 16.5 19.5 12 22 C7.5 19.5 4 16 4 11 V5 Z",
        ["logo-bolt"] = "M13.2 7 L9 13 H12 L10.8 18 L15 12 H12 Z",
        ["diagnostics"] = "M4 18 A8 8 0 0 1 20 18 M12 18 L15.5 12 M12 4 V6 M5.5 8.5 L7 9.7 M18.5 8.5 L17 9.7",
        ["config"] = "M4 7 H11 M15 7 H20 M4 12 H6 M10 12 H20 M4 17 H13 M17 17 H20 M13 5.5 A1.5 1.5 0 1 0 13.01 5.5 M8 10.5 A1.5 1.5 0 1 0 8.01 10.5 M15 15.5 A1.5 1.5 0 1 0 15.01 15.5",
        ["stretch"] = "M3 5 H21 V16 H3 Z M8 20 H16 M12 16 V20 M8 9 L6 11 L8 13 M16 9 L18 11 L16 13",
        ["crosshair"] = "M12 3 V8 M12 16 V21 M3 12 H8 M16 12 H21 M12 10 A2 2 0 1 0 12.01 10",
        ["camera"] = "M3 8 H8 L10 5 H14 L16 8 H21 V19 H3 Z M12 10.5 A3.5 3.5 0 1 0 12.01 10.5",
        ["raid"] = "M12 8 A4 4 0 1 0 12.01 8 M12 8 V5 M12 4 L14.5 3 M9.5 6.5 L7 4 M14.5 6.5 L17 4 M7 19 H17",
        ["genetics"] = "M5 19 C5 11 11 5 19 5 C19 13 14 19 5 19 Z M5 19 C8 15 11 12 15 10",
        ["tweaks"] = "M12 3 V12 M7 6.5 A7.5 7.5 0 1 0 17 6.5",
        ["cleanup"] = "M14 4 L20 10 M13 7 L6 14 C5 15 5 17 6 18 C7 19 9 19 10 18 L17 11 M9 11 L13 15 M19 15 V20 M16.5 17.5 H21.5",
        ["shield"] = "M12 3 L20 6 V12 C20 17 16 20 12 21.5 C8 20 4 17 4 12 V6 Z M9 12 L11.2 14.2 L15.2 10",
        ["minimize"] = "M5 12 H19",
        ["maximize"] = "M5 5 H19 V19 H5 Z",
        ["restore"] = "M8 8 H19 V19 H8 Z M5 16 V5 H16",
        ["close"] = "M6 6 L18 18 M18 6 L6 18",
        ["check"] = "M4 12.5 L9.5 18 L20 6.5",
        ["copy"] = "M9 9 H19 V19 H9 Z M5 15 V5 H15",
        ["refresh"] = "M20 12 A8 8 0 1 1 17 6 M20 3 V6 H17",
        ["folder"] = "M3 6 H10 L12 8 H21 V19 H3 Z",
        ["power"] = "M12 3 V11 M7 6 A7 7 0 1 0 17 6",
        ["info"] = "M12 11 V16 M12 7.5 V8 M12 3 A9 9 0 1 0 12.01 3",
        ["warning"] = "M12 4 L21 19 H3 Z M12 10 V14 M12 16.5 V17",
        ["wrench"] = "M14 6 A4 4 0 0 0 8 9 L4 13 A1.8 1.8 0 0 0 6.5 15.5 L10.5 11.5 A4 4 0 0 0 13.5 5.5 L11.5 7.5 L9.5 6.5 L10.5 4.5 Z",
        ["bolt"] = "M13 3 L5 14 H11 L10 21 L19 10 H13 Z",
        ["trash"] = "M4 7 H20 M9 7 V4 H15 V7 M6 7 L7 20 H17 L18 7 M10 11 V16 M14 11 V16",
        ["plus"] = "M12 5 V19 M5 12 H19",
        ["download"] = "M12 4 V15 M7.5 10.5 L12 15 L16.5 10.5 M5 19 H19",
        ["play"] = "M7 4.5 L19 12 L7 19.5 Z",
        ["about"] = "M12 3 A9 9 0 1 0 12.01 3 M12 8 V8.2 M12 11 V16",
        ["keyboard"] = "M3 7 H21 V17 H3 Z M6 10 H7.5 M10 10 H11.5 M14 10 H15.5 M18 10 H18.5 M7 14 H17",
        ["external"] = "M10 5 H5 V19 H19 V14 M14 4 H20 V10 M20 4 L11 13"
    };

    public static Geometry GetGeometry(string name)
    {
        if (!Data.TryGetValue(name, out var d)) d = Data["info"];
        return Geometry.Parse(d);
    }

    /// <summary>Возвращает Viewbox с векторной иконкой, окрашенной ресурсом кисти (например, "Brush.Muted").</summary>
    public static Viewbox Make(string name, double size = 16, string colorKey = "Brush.Text", double thickness = 1.5)
    {
        var path = new System.Windows.Shapes.Path
        {
            Data = GetGeometry(name),
            StrokeThickness = thickness,
            StrokeStartLineCap = PenLineCap.Round,
            StrokeEndLineCap = PenLineCap.Round,
            StrokeLineJoin = PenLineJoin.Round,
            Stroke = Brushes.White,
            Fill = name == "play" ? Brushes.White : null,
            SnapsToDevicePixels = true
        };
        if (!string.IsNullOrEmpty(colorKey))
        {
            path.SetResourceReference(System.Windows.Shapes.Path.StrokeProperty, colorKey);
            if (name == "play") path.SetResourceReference(System.Windows.Shapes.Path.FillProperty, colorKey);
        }
        var vb = new Viewbox
        {
            Width = size,
            Height = size,
            Child = path,
            Stretch = Stretch.Uniform,
            SnapsToDevicePixels = true
        };
        return vb;
    }
}
