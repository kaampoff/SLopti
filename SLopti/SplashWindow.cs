namespace SLopti;

using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using SLopti.Core;

/// <summary>Экран запуска SLopti: логотип рисуется контуром, молния проявляется, полоса загрузки заполняется.</summary>
public class SplashWindow : Window
{
    private readonly Border _root;
    private readonly Border _progressFill;

    public SplashWindow()
    {
        Width = 400;
        Height = 230;
        WindowStyle = WindowStyle.None;
        AllowsTransparency = true;
        Background = Brushes.Transparent;
        ResizeMode = ResizeMode.NoResize;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        ShowInTaskbar = false;
        Topmost = true;
        Title = "SLopti";

        _root = new Border
        {
            CornerRadius = new CornerRadius(12),
            BorderThickness = new Thickness(1),
            Padding = new Thickness(26, 22, 26, 22),
            Opacity = 0
        };
        _root.SetResourceReference(Border.BackgroundProperty, "Brush.Bg");
        _root.SetResourceReference(Border.BorderBrushProperty, "Brush.BorderStrong");
        _root.MouseLeftButtonDown += (_, e) => { if (e.ButtonState == System.Windows.Input.MouseButtonState.Pressed) DragMove(); };

        var sp = new StackPanel { VerticalAlignment = VerticalAlignment.Center };

        // Логотип: щит рисуется контуром, молния проявляется
        var canvas = new Canvas { Width = 24, Height = 24 };
        var shield = new Path
        {
            Data = IconFactory.GetGeometry("logo"),
            StrokeThickness = 1.8,
            StrokeLineJoin = PenLineJoin.Round,
            StrokeStartLineCap = PenLineCap.Round,
            StrokeEndLineCap = PenLineCap.Round,
            Fill = Brushes.Transparent
        };
        shield.SetResourceReference(Shape.StrokeProperty, "Brush.Accent");
        var bolt = new Path
        {
            Data = IconFactory.GetGeometry("logo-bolt"),
            Opacity = 0
        };
        bolt.SetResourceReference(Shape.FillProperty, "Brush.Accent");
        canvas.Children.Add(shield);
        canvas.Children.Add(bolt);
        var logoBox = new Viewbox { Width = 66, Height = 66, Child = canvas, HorizontalAlignment = HorizontalAlignment.Center };
        sp.Children.Add(logoBox);

        var title = Ui.Text("SLopti", 23, "Brush.Text", FontWeights.SemiBold);
        title.HorizontalAlignment = HorizontalAlignment.Center;
        title.Margin = new Thickness(0, 12, 0, 0);
        sp.Children.Add(title);

        var sub = Ui.Mono("v" + AppInfo.Version + " · EAC Safe", 11.5, "Brush.Muted");
        sub.HorizontalAlignment = HorizontalAlignment.Center;
        sub.Margin = new Thickness(0, 3, 0, 0);
        sp.Children.Add(sub);

        var track = new Border { Height = 3, CornerRadius = new CornerRadius(1.5), Margin = new Thickness(30, 18, 30, 0), ClipToBounds = true };
        track.SetResourceReference(Border.BackgroundProperty, "Brush.Border");
        _progressFill = new Border
        {
            Height = 3,
            CornerRadius = new CornerRadius(1.5),
            HorizontalAlignment = HorizontalAlignment.Left,
            RenderTransformOrigin = new Point(0, 0.5),
            RenderTransform = new ScaleTransform(0, 1)
        };
        _progressFill.SetResourceReference(Border.BackgroundProperty, "Brush.Accent");
        track.Child = _progressFill;
        sp.Children.Add(track);

        var hint = Ui.Text("Запуск…", 11.5, "Brush.Dim");
        hint.HorizontalAlignment = HorizontalAlignment.Center;
        hint.Margin = new Thickness(0, 8, 0, 0);
        sp.Children.Add(hint);

        _root.Child = sp;
        Content = _root;

        Loaded += (_, _) => PlayAnimation(shield, bolt);
    }

    private void PlayAnimation(Path shield, Path bolt)
    {
        var ease = new CubicEase { EasingMode = EasingMode.EaseOut };

        _root.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(180)) { EasingFunction = ease });

        // Контур щита рисуется (длина пути около 78 единиц в координатах 24×24)
        shield.StrokeDashArray = new DoubleCollection { 90, 90 };
        shield.BeginAnimation(Shape.StrokeDashOffsetProperty, new DoubleAnimation(90, 0, TimeSpan.FromMilliseconds(620))
        {
            EasingFunction = ease
        });
        bolt.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(260))
        {
            BeginTime = TimeSpan.FromMilliseconds(420),
            EasingFunction = ease
        });

        // Полоса прогресса: 0 → 100% за 850 мс
        var scale = (ScaleTransform)_progressFill.RenderTransform;
        scale.BeginAnimation(ScaleTransform.ScaleXProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(850))
        {
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseInOut }
        });
    }

    public void CloseAnimated()
    {
        var anim = new DoubleAnimation(0, TimeSpan.FromMilliseconds(160));
        anim.Completed += (_, _) => Close();
        _root.BeginAnimation(OpacityProperty, anim);
    }
}
