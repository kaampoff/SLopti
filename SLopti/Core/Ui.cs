namespace SLopti.Core;

using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Media;

/// <summary>Фабрика UI-элементов в единой дизайн-системе SLopti (без XAML-страниц).</summary>
public static class Ui
{
    public static Style SysStyle(string key) => (Style)Application.Current.FindResource(key);

    // ---------- Текст ----------
    public static TextBlock Text(string text, double size = 13, string colorKey = "Brush.Text", FontWeight? weight = null, bool mono = false, bool wrap = false)
    {
        var tb = new TextBlock
        {
            Text = text,
            FontSize = size,
            FontFamily = (FontFamily)Application.Current.FindResource(mono ? "Font.Mono" : "Font.UI"),
            TextWrapping = wrap ? TextWrapping.Wrap : TextWrapping.NoWrap,
            VerticalAlignment = VerticalAlignment.Center
        };
        tb.SetResourceReference(TextBlock.ForegroundProperty, colorKey);
        if (weight.HasValue) tb.FontWeight = weight.Value;
        if (mono)
        {
            Typography.SetNumeralAlignment(tb, FontNumeralAlignment.Tabular);
        }
        return tb;
    }

    public static TextBlock Title(string text) => Text(text, 20, "Brush.Text", FontWeights.SemiBold);

    public static TextBlock H2(string text) => Text(text, 13.5, "Brush.Text", FontWeights.SemiBold);

    public static TextBlock Sub(string text) => Text(text, 12.5, "Brush.Muted", wrap: true);

    public static TextBlock Mono(string text, double size = 12.5, string colorKey = "Brush.Text", FontWeight? weight = null)
        => Text(text, size, colorKey, weight, mono: true);

    // ---------- Контейнеры ----------
    public static Border Card(UIElement child, double pad = 16, double radius = 6)
    {
        var b = new Border
        {
            CornerRadius = new CornerRadius(radius),
            BorderThickness = new Thickness(1),
            Padding = new Thickness(pad),
            Child = child
        };
        b.SetResourceReference(Border.BackgroundProperty, "Brush.Surface");
        b.SetResourceReference(Border.BorderBrushProperty, "Brush.Border");
        return b;
    }

    /// <summary>Карточка с заголовком, подзаголовком и телом.</summary>
    public static Border Section(string title, string subtitle, UIElement body, double pad = 16)
    {
        var sp = new StackPanel();
        sp.Children.Add(H2(title));
        if (!string.IsNullOrEmpty(subtitle))
        {
            var sub = Sub(subtitle);
            sub.Margin = new Thickness(0, 4, 0, 0);
            sp.Children.Add(sub);
        }
        if (body != null)
        {
            if (body is FrameworkElement fe) fe.Margin = new Thickness(0, 12, 0, 0);
            sp.Children.Add(body);
        }
        return Card(sp, pad);
    }

    public static StackPanel VStack(double gap = 0, params UIElement[] children)
    {
        var sp = new StackPanel();
        foreach (var c in children)
        {
            if (c is FrameworkElement fe && gap > 0 && sp.Children.Count > 0) fe.Margin = new Thickness(fe.Margin.Left, fe.Margin.Top + gap, fe.Margin.Right, fe.Margin.Bottom);
            if (c != null) sp.Children.Add(c);
        }
        return sp;
    }

    public static StackPanel HStack(double gap = 8, params UIElement[] children)
    {
        var sp = new StackPanel { Orientation = Orientation.Horizontal };
        foreach (var c in children)
        {
            if (c is FrameworkElement fe && gap > 0 && sp.Children.Count > 0) fe.Margin = new Thickness(fe.Margin.Left + gap, fe.Margin.Top, fe.Margin.Right, fe.Margin.Bottom);
            if (c != null) sp.Children.Add(c);
        }
        return sp;
    }

    public static Border Divider()
    {
        var b = new Border { Height = 1, Margin = new Thickness(0, 10, 0, 10) };
        b.SetResourceReference(Border.BackgroundProperty, "Brush.Border");
        return b;
    }

    // ---------- Кнопки ----------
    public static Button Btn(string text, RoutedEventHandler click, string styleKey = "Btn.Secondary", string icon = null, double height = 32)
    {
        var btn = new Button
        {
            Style = SysStyle(styleKey),
            Height = height,
            MinWidth = 72
        };
        if (icon != null)
        {
            var sp = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            var ic = IconFactory.Make(icon, 15, styleKey == "Btn.Primary" ? "Brush.AccentText" : (styleKey == "Btn.Outline" ? "Brush.Accent" : "Brush.Text"));
            ic.Margin = new Thickness(0, 0, 7, 0);
            ic.VerticalAlignment = VerticalAlignment.Center;
            sp.Children.Add(ic);
            sp.Children.Add(new TextBlock { Text = text, VerticalAlignment = VerticalAlignment.Center });
            btn.Content = sp;
        }
        else
        {
            btn.Content = text;
        }
        if (click != null) btn.Click += click;
        return btn;
    }

    public static Button IconBtn(string icon, string tooltip, RoutedEventHandler click, string styleKey = "Btn.Icon", double size = 16)
    {
        var btn = new Button
        {
            Style = SysStyle(styleKey),
            Content = IconFactory.Make(icon, size, "Brush.Muted"),
            ToolTip = tooltip
        };
        if (click != null) btn.Click += click;
        return btn;
    }

    // ---------- Поля ввода ----------
    public static TextBox Input(string text = "", string placeholder = null, double width = double.NaN, bool mono = false)
    {
        var tb = new TextBox
        {
            Style = SysStyle(mono ? "Input.Text.Mono" : "Input.Text"),
            Text = text ?? ""
        };
        if (!double.IsNaN(width)) tb.Width = width;
        if (!string.IsNullOrEmpty(placeholder))
        {
            // Простейший водяной знак через Tag и стиль не требуется — подсказка в ToolTip
            tb.ToolTip = placeholder;
        }
        return tb;
    }

    public static ComboBox Combo(IEnumerable<string> items, int selected = 0, double width = double.NaN)
    {
        var cb = new ComboBox { Style = SysStyle("Input.Combo") };
        if (!double.IsNaN(width)) cb.Width = width;
        foreach (var it in items) cb.Items.Add(it);
        if (cb.Items.Count > 0) cb.SelectedIndex = Math.Clamp(selected, 0, cb.Items.Count - 1);
        return cb;
    }

    public static CheckBox Check(string text, bool isChecked = false)
    {
        return new CheckBox
        {
            Style = SysStyle("Check.Dark"),
            Content = text,
            IsChecked = isChecked,
            VerticalAlignment = VerticalAlignment.Center
        };
    }

    // ---------- Бейджи ----------
    public static Border Badge(string text, string colorKey, string softKey, bool mono = false)
    {
        var tb = Text(text, 11, colorKey, FontWeights.SemiBold, mono: mono);
        var b = new Border
        {
            CornerRadius = new CornerRadius(4),
            Padding = new Thickness(7, 2, 7, 2),
            VerticalAlignment = VerticalAlignment.Center,
            Child = tb,
            HorizontalAlignment = HorizontalAlignment.Left
        };
        b.SetResourceReference(Border.BackgroundProperty, softKey);
        return b;
    }

    public static Border StatusBadge(StatusKind kind)
    {
        return kind switch
        {
            StatusKind.Ok => Badge("НОРМА", "Brush.Success", "Brush.SuccessSoft"),
            StatusKind.Warn => Badge("ВНИМАНИЕ", "Brush.Warn", "Brush.WarnSoft"),
            StatusKind.Critical => Badge("КРИТИЧНО", "Brush.Danger", "Brush.DangerSoft"),
            _ => Badge("ИНФО", "Brush.Muted", "Brush.Hover")
        };
    }

    // ---------- Табличные строки ----------
    public static Grid Row(params (UIElement el, GridLength width)[] cells)
    {
        var g = new Grid { Margin = new Thickness(0, 6, 0, 6) };
        for (int i = 0; i < cells.Length; i++)
        {
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = cells[i].width });
            if (cells[i].el is FrameworkElement fe && i > 0) fe.Margin = new Thickness(8, 0, 0, 0);
            Grid.SetColumn(cells[i].el, i);
            g.Children.Add(cells[i].el);
        }
        return g;
    }

    public static GridLength Star(double w = 1) => new(w, GridUnitType.Star);
    public static GridLength Px(double w) => new(w, GridUnitType.Pixel);
    public static GridLength Auto => GridLength.Auto;

    // ---------- Прогресс-бар ----------
    public static Border ProgressTrack(out Border fill, double height = 6)
    {
        var track = new Border { Height = height, CornerRadius = new CornerRadius(height / 2) };
        track.SetResourceReference(Border.BackgroundProperty, "Brush.Border");
        fill = new Border
        {
            Height = height,
            CornerRadius = new CornerRadius(height / 2),
            HorizontalAlignment = HorizontalAlignment.Left,
            Width = 0
        };
        fill.SetResourceReference(Border.BackgroundProperty, "Brush.Accent");
        track.Child = fill;
        return track;
    }
}

public enum StatusKind { Ok, Warn, Critical, Info }
