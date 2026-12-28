namespace SLopti.Core;

using System.Windows.Input;

/// <summary>Преобразование клавиш и кнопок мыши WPF в имена клавиш, которые понимает Rust (keys.cfg).</summary>
public static class KeyNameMapper
{
    public static string MapKey(Key key)
    {
        if (key >= Key.A && key <= Key.Z) return key.ToString();
        if (key >= Key.D0 && key <= Key.D9) return ((int)(key - Key.D0)).ToString();
        if (key >= Key.NumPad0 && key <= Key.NumPad9) return ((int)(key - Key.NumPad0)).ToString();
        if (key >= Key.F1 && key <= Key.F24) return "f" + ((int)key - (int)Key.F1 + 1);

        return key switch
        {
            Key.Space => "space",
            Key.Tab => "tab",
            Key.Return => "return",
            Key.Back => "backspace",
            Key.CapsLock => "capslock",
            Key.LeftShift => "shift",
            Key.RightShift => "rightshift",
            Key.LeftCtrl => "ctrl",
            Key.RightCtrl => "rightctrl",
            Key.LeftAlt => "alt",
            Key.RightAlt => "rightalt",
            Key.Up => "uparrow",
            Key.Down => "downarrow",
            Key.Left => "leftarrow",
            Key.Right => "rightarrow",
            Key.Insert => "insert",
            Key.Delete => "delete",
            Key.Home => "home",
            Key.End => "end",
            Key.PageUp => "pageup",
            Key.PageDown => "pagedown",
            Key.PrintScreen => "printscreen",
            Key.Scroll => "scrolllock",
            Key.Pause => "pause",
            Key.OemTilde => "backquote",
            Key.OemMinus => "-",
            Key.OemPlus => "=",
            Key.OemOpenBrackets => "[",
            Key.OemCloseBrackets => "]",
            Key.OemPipe => "backslash",
            Key.OemSemicolon => ";",
            Key.OemQuotes => "'",
            Key.OemComma => ",",
            Key.OemPeriod => ".",
            Key.OemQuestion => "/",
            Key.Add => "kp+",
            Key.Subtract => "kp-",
            Key.Multiply => "kp*",
            Key.Divide => "kp/",
            Key.Decimal => "kp.",
            _ => null
        };
    }

    public static string MapMouse(MouseButton button) => button switch
    {
        MouseButton.Left => "mouse1",
        MouseButton.Right => "mouse2",
        MouseButton.Middle => "mouse3",
        MouseButton.XButton1 => "mouse4",
        MouseButton.XButton2 => "mouse5",
        _ => null
    };
}
