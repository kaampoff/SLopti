namespace SLopti.Core;

using System.Windows;
using System.Windows.Media;

public enum CrosshairType
{
    Cross,
    TCross,
    Dot,
    Circle,
    Chevron,
    Combo
}

/// <summary>Настройки прицела + сериализация в компактную строку-код.</summary>
public sealed class CrosshairSettings
{
    public CrosshairType Type { get; set; } = CrosshairType.Cross;
    public double Length { get; set; } = 8;
    public double Thickness { get; set; } = 2;
    public double Gap { get; set; } = 4;
    public double Rounding { get; set; } = 1; // 0 - прямые края, 1 - скруглённые
    public bool CenterDot { get; set; } = false;
    public double DotSize { get; set; } = 3;
    public bool Outline { get; set; } = true;
    public double OutlineThickness { get; set; } = 1;
    public double Opacity { get; set; } = 1.0;
    public double OffsetX { get; set; } = 0;
    public double OffsetY { get; set; } = 0;
    public string ColorHex { get; set; } = "#FFFFFFFF";

    public Color Color => ParseColor(ColorHex);

    public CrosshairSettings Clone() => (CrosshairSettings)MemberwiseClone();

    public static Color ParseColor(string hex)
    {
        try { return (Color)ColorConverter.ConvertFromString(hex); }
        catch { return Colors.White; }
    }

    public string ToCode()
    {
        return $"SLX1;t={(int)Type};l={Length:0.#};th={Thickness:0.#};g={Gap:0.#};r={Rounding:0.#};d={(CenterDot ? 1 : 0)};ds={DotSize:0.#};o={(Outline ? 1 : 0)};ot={OutlineThickness:0.#};op={(int)Math.Round(Opacity * 100)};x={OffsetX:0.#};y={OffsetY:0.#};c={ColorHex.TrimStart('#')}";
    }

    public static CrosshairSettings FromCode(string code)
    {
        var s = new CrosshairSettings();
        if (string.IsNullOrWhiteSpace(code)) return s;
        code = code.Trim();
        if (!code.StartsWith("SLX1", StringComparison.OrdinalIgnoreCase)) return s;
        foreach (var part in code.Split(';').Skip(1))
        {
            var kv = part.Split('=');
            if (kv.Length != 2) continue;
            var k = kv[0].Trim().ToLowerInvariant();
            var v = kv[1].Trim();
            switch (k)
            {
                case "t": if (int.TryParse(v, out var t)) s.Type = (CrosshairType)Math.Clamp(t, 0, 5); break;
                case "l": if (double.TryParse(v, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var l)) s.Length = Math.Clamp(l, 0, 60); break;
                case "th": if (double.TryParse(v, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var th)) s.Thickness = Math.Clamp(th, 1, 12); break;
                case "g": if (double.TryParse(v, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var g)) s.Gap = Math.Clamp(g, 0, 40); break;
                case "r": if (double.TryParse(v, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var r)) s.Rounding = Math.Clamp(r, 0, 1); break;
                case "d": s.CenterDot = v == "1"; break;
                case "ds": if (double.TryParse(v, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var ds)) s.DotSize = Math.Clamp(ds, 1, 12); break;
                case "o": s.Outline = v == "1"; break;
                case "ot": if (double.TryParse(v, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var ot)) s.OutlineThickness = Math.Clamp(ot, 0.5, 4); break;
                case "op": if (int.TryParse(v, out var op)) s.Opacity = Math.Clamp(op, 10, 100) / 100.0; break;
                case "x": if (double.TryParse(v, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var x)) s.OffsetX = Math.Clamp(x, -500, 500); break;
                case "y": if (double.TryParse(v, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var y)) s.OffsetY = Math.Clamp(y, -500, 500); break;
                case "c": s.ColorHex = "#" + (v.Length == 6 ? "FF" + v : v); break;
            }
        }
        return s;
    }
}

/// <summary>Отрисовка прицела (общая для превью и оверлея). Только векторная графика, без взаимодействия с игрой.</summary>
public static class CrosshairRenderer
{
    public static void Draw(DrawingContext dc, CrosshairSettings s, Point c)
    {
        double len = s.Length, th = s.Thickness, gap = s.Gap;
        var mainColor = s.Color;
        var outlineColor = Color.FromArgb(230, 0, 0, 0);
        var round = s.Rounding > 0.5 ? PenLineCap.Round : PenLineCap.Flat;
        double arrowHalf = Math.Max(4, gap + len * 0.6);

        // 1) Обводка (толще, чёрная) - рисуется под основным цветом
        if (s.Outline)
        {
            dc.PushOpacity(Math.Clamp(s.Opacity, 0.05, 1));
            var op = MakePen(outlineColor, th + s.OutlineThickness * 2, round);
            DrawShapes(dc, s, c, op, len, gap, arrowHalf);
            dc.Pop();
        }

        dc.PushOpacity(Math.Clamp(s.Opacity, 0.05, 1));
        var pen = MakePen(mainColor, th, round);
        DrawShapes(dc, s, c, pen, len, gap, arrowHalf);
        dc.Pop();
    }

    private static Pen MakePen(Color color, double thickness, PenLineCap cap)
    {
        return new Pen(new SolidColorBrush(color), thickness)
        {
            StartLineCap = cap,
            EndLineCap = cap,
            LineJoin = PenLineJoin.Round
        };
    }

    private static void DrawShapes(DrawingContext dc, CrosshairSettings s, Point c, Pen pen, double len, double gap, double arrowHalf)
    {
        double cx = c.X, cy = c.Y;
        switch (s.Type)
        {
            case CrosshairType.Cross:
                Line(dc, pen, cx - gap - len, cy, cx - gap, cy);
                Line(dc, pen, cx + gap, cy, cx + gap + len, cy);
                Line(dc, pen, cx, cy - gap - len, cx, cy - gap);
                Line(dc, pen, cx, cy + gap, cx, cy + gap + len);
                break;
            case CrosshairType.TCross:
                Line(dc, pen, cx - gap - len, cy, cx - gap, cy);
                Line(dc, pen, cx + gap, cy, cx + gap + len, cy);
                Line(dc, pen, cx, cy + gap, cx, cy + gap + len);
                break;
            case CrosshairType.Dot:
                break;
            case CrosshairType.Circle:
                {
                    double r = gap + len;
                    dc.DrawEllipse(null, pen, c, r, r);
                    break;
                }
            case CrosshairType.Chevron:
                {
                    double apexY = cy + gap;
                    var g = new StreamGeometry();
                    using (var ctx = g.Open())
                    {
                        ctx.BeginFigure(new Point(cx - arrowHalf, apexY - len), false, false);
                        ctx.LineTo(new Point(cx, apexY), true, true);
                        ctx.LineTo(new Point(cx + arrowHalf, apexY - len), true, true);
                    }
                    dc.DrawGeometry(null, pen, g);
                    break;
                }
            case CrosshairType.Combo:
                {
                    double r = gap + len;
                    dc.DrawEllipse(null, pen, c, r, r);
                    Line(dc, pen, cx - gap - len, cy, cx - gap, cy);
                    Line(dc, pen, cx + gap, cy, cx + gap + len, cy);
                    Line(dc, pen, cx, cy - gap - len, cx, cy - gap);
                    Line(dc, pen, cx, cy + gap, cx, cy + gap + len);
                    break;
                }
        }

        if (s.CenterDot || s.Type == CrosshairType.Dot)
        {
            double dotR = Math.Max(1.0, (s.Type == CrosshairType.Dot ? s.DotSize : s.DotSize) / 2.0);
            dc.DrawEllipse(new SolidColorBrush(pen.Brush is SolidColorBrush sb ? sb.Color : Colors.White), null, c, dotR, dotR);
        }
    }

    private static void Line(DrawingContext dc, Pen pen, double x1, double y1, double x2, double y2)
    {
        dc.DrawLine(pen, new Point(x1, y1), new Point(x2, y2));
    }
}
