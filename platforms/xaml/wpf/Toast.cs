using System;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Threading;

namespace Vaporsoft;

public partial class Toast
{
    static readonly ConditionalWeakTable<Window, Host> Hosts = [];

    /// <summary>Shows a message at the bottom right of the window for a few seconds. It stays while the pointer is on it.</summary>
    /// <param name="near">The window, or any control in it.</param>
    /// <param name="title">What happened.</param>
    /// <param name="message">More, in one sentence.</param>
    /// <param name="kind">The colour of the icon.</param>
    public static void Show(DependencyObject near, string title, string? message = null, StatusKind kind = StatusKind.Neutral)
    {
        if (Window.GetWindow(near) is not { } window) return;
        if (!Hosts.TryGetValue(window, out var host))
        {
            if (Below<AdornerDecorator>(window) is not { Child: { } content } layer) return;
            Hosts.Add(window, host = new Host(content));
            layer.AdornerLayer.Add(host);
        }
        var toast = new Toast { Title = title, Message = message, Kind = kind, Margin = new Thickness(0, 8, 0, 0) };
        host.Messages.Children.Add(toast);
        // Long enough to read: four seconds, and more for more words.
        var timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(4 + (title.Length + (message?.Length ?? 0)) / 20.0) };
        timer.Tick += (_, _) =>
        {
            if (toast.IsMouseOver) return;
            timer.Stop();
            host.Messages.Children.Remove(toast);
        };
        timer.Start();
    }

    static T? Below<T>(DependencyObject o) where T : class =>
        Enumerable.Range(0, VisualTreeHelper.GetChildrenCount(o)).Select(i => VisualTreeHelper.GetChild(o, i)).Select(c => c as T ?? Below<T>(c)).FirstOrDefault(c => c != null);

    // Lies over the content of the window. Only the messages take the mouse.
    sealed class Host : Adorner
    {
        public StackPanel Messages { get; } = new() { HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(16, 16, 16, 44) };

        public Host(UIElement content) : base(content) => AddVisualChild(Messages);

        protected override int VisualChildrenCount => 1;
        protected override Visual GetVisualChild(int index) => Messages;

        protected override Size MeasureOverride(Size constraint)
        {
            Messages.Measure(AdornedElement.RenderSize);
            return AdornedElement.RenderSize;
        }

        protected override Size ArrangeOverride(Size finalSize)
        {
            Messages.Arrange(new Rect(finalSize));
            return finalSize;
        }
    }
}
