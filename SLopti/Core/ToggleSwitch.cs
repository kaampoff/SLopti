namespace SLopti.Core;

using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;

/// <summary>Кастомный тумблер с плавной анимацией (без WPF ToggleButton-шаблона).</summary>
public class ToggleSwitch : Grid
{
    private readonly Border _track;
    private readonly Border _knob;
    private readonly TranslateTransform _shift = new();
    private bool _isChecked;

    public event EventHandler CheckedChanged;

    public bool IsChecked
    {
        get => _isChecked;
        set
        {
            if (_isChecked == value) return;
            _isChecked = value;
            Animate();
            CheckedChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    public ToggleSwitch()
    {
        Width = 40;
        Height = 22;
        Background = Brushes.Transparent;
        Cursor = System.Windows.Input.Cursors.Hand;
        SnapsToDevicePixels = true;

        _track = new Border
        {
            Width = 40,
            Height = 22,
            CornerRadius = new CornerRadius(11),
            BorderThickness = new Thickness(1)
        };
        _track.SetResourceReference(Border.BackgroundProperty, "Brush.BorderStrong");
        _track.SetResourceReference(Border.BorderBrushProperty, "Brush.BorderStrong");

        _knob = new Border
        {
            Width = 16,
            Height = 16,
            CornerRadius = new CornerRadius(8),
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(3, 0, 0, 0),
            RenderTransform = _shift
        };
        _knob.SetResourceReference(Border.BackgroundProperty, "Brush.Text");

        Children.Add(_track);
        Children.Add(_knob);
        UpdateVisual(false);
    }

    protected override void OnMouseLeftButtonDown(System.Windows.Input.MouseButtonEventArgs e)
    {
        base.OnMouseLeftButtonDown(e);
        IsChecked = !IsChecked;
        e.Handled = true;
    }

    private void Animate()
    {
        double to = _isChecked ? 18 : 0;
        var anim = new DoubleAnimation
        {
            To = to,
            Duration = TimeSpan.FromMilliseconds(180),
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
        };
        _shift.BeginAnimation(TranslateTransform.XProperty, anim);

        if (_isChecked)
        {
            _track.SetResourceReference(Border.BackgroundProperty, "Brush.Accent");
            _track.SetResourceReference(Border.BorderBrushProperty, "Brush.Accent");
        }
        else
        {
            _track.SetResourceReference(Border.BackgroundProperty, "Brush.BorderStrong");
            _track.SetResourceReference(Border.BorderBrushProperty, "Brush.BorderStrong");
        }
    }

    private void UpdateVisual(bool animate)
    {
        _shift.X = _isChecked ? 18 : 0;
        if (!animate) UpdateTrack();
        else Animate();
    }

    private void UpdateTrack()
    {
        if (_isChecked)
        {
            _track.SetResourceReference(Border.BackgroundProperty, "Brush.Accent");
            _track.SetResourceReference(Border.BorderBrushProperty, "Brush.Accent");
        }
        else
        {
            _track.SetResourceReference(Border.BackgroundProperty, "Brush.BorderStrong");
            _track.SetResourceReference(Border.BorderBrushProperty, "Brush.BorderStrong");
        }
    }
}
