namespace SLopti.Core;

using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;

/// <summary>Прозрачный click-through оверлей прицела поверх всех окон. Не взаимодействует с RustClient.exe.</summary>
public class CrosshairOverlayWindow : Window
{
    private readonly CrosshairSettings _settings;
    public CrosshairSettings Settings => _settings;

    public CrosshairOverlayWindow(CrosshairSettings settings)
    {
        _settings = settings;
        WindowStyle = WindowStyle.None;
        AllowsTransparency = true;
        Background = Brushes.Transparent;
        Topmost = true;
        ShowInTaskbar = false;
        ShowActivated = false;
        ResizeMode = ResizeMode.NoResize;
        Focusable = false;
        IsHitTestVisible = false;
        SizeToContent = SizeToContent.Manual;
        WindowStartupLocation = WindowStartupLocation.Manual;
        Title = "SLopti Crosshair Overlay";
        UpdateBoundsAndPosition();
        UpdateVisual();
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        var hwnd = new WindowInteropHelper(this).Handle;
        int ex = NativeMethods.GetWindowLongPtr(hwnd, NativeMethods.GWL_EXSTYLE).ToInt32();
        ex |= NativeMethods.WS_EX_TRANSPARENT | NativeMethods.WS_EX_LAYERED | NativeMethods.WS_EX_TOOLWINDOW | NativeMethods.WS_EX_NOACTIVATE;
        NativeMethods.SetWindowLongPtr(hwnd, NativeMethods.GWL_EXSTYLE, new IntPtr(ex));
        NativeMethods.SetWindowPos(hwnd, NativeMethods.HWND_TOPMOST, 0, 0, 0, 0, NativeMethods.SWP_NOMOVE | NativeMethods.SWP_NOSIZE | NativeMethods.SWP_NOACTIVATE);
    }

    public void UpdateBoundsAndPosition()
    {
        double span = Math.Max(_settings.Gap + _settings.Length + _settings.Thickness + _settings.OutlineThickness, 6) + _settings.DotSize + 24;
        double size = Math.Max(64, Math.Ceiling(span * 2 + 32));
        Width = size;
        Height = size;
        double centerX = SystemParameters.PrimaryScreenWidth / 2.0 + _settings.OffsetX;
        double centerY = SystemParameters.PrimaryScreenHeight / 2.0 + _settings.OffsetY;
        Left = centerX - size / 2.0;
        Top = centerY - size / 2.0;
    }

    public void UpdateVisual()
    {
        UpdateBoundsAndPosition();
        InvalidateVisual();
    }

    protected override void OnRender(DrawingContext drawingContext)
    {
        base.OnRender(drawingContext);
        drawingContext.DrawRectangle(Brushes.Transparent, null, new Rect(0, 0, ActualWidth, ActualHeight));
        CrosshairRenderer.Draw(drawingContext, _settings, new Point(ActualWidth / 2.0, ActualHeight / 2.0));
    }
}
