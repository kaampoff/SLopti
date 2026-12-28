namespace SLopti.Pages;

using System.Windows;
using System.Windows.Controls;
using SLopti.Core;

/// <summary>Базовый класс страницы: заголовок + прокручиваемый контент.</summary>
public abstract class PageBase : UserControl
{
    protected MainWindow Host { get; }
    protected StackPanel Root { get; }

    protected PageBase(MainWindow host)
    {
        Host = host;
        var scroll = new ScrollViewer
        {
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            Padding = new Thickness(24, 20, 24, 28),
            Focusable = false
        };
        Root = new StackPanel();
        scroll.Content = Root;
        Content = scroll;
    }

    protected void AddHeader(string title, string subtitle)
    {
        var t = Ui.Title(title);
        Root.Children.Add(t);
        var s = Ui.Sub(subtitle);
        s.Margin = new Thickness(0, 4, 0, 16);
        Root.Children.Add(s);
    }

    protected void Add(UIElement el, double top = 0, double bottom = 0)
    {
        if (el is FrameworkElement fe)
        {
            if (top != 0 || bottom != 0)
                fe.Margin = new Thickness(fe.Margin.Left, fe.Margin.Top + top, fe.Margin.Right, fe.Margin.Bottom + bottom);
        }
        Root.Children.Add(el);
    }

    /// <summary>Обёртка страницы, которая не прокручивается (для вкладок с собственным скроллом).</summary>
    protected static ScrollViewer MakeScroll(UIElement content)
    {
        return new ScrollViewer
        {
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            Padding = new Thickness(24, 20, 24, 28),
            Focusable = false,
            Content = content
        };
    }

    public virtual void OnActivated() { }
    public virtual void OnDeactivated() { }
}
