using System;
using System.Runtime.CompilerServices;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;

namespace Vaporsoft;

public partial class Toast
{
    static readonly ConditionalWeakTable<XamlRoot, Host> Hosts = [];

    /// <summary>Shows a message at the bottom right of the window for a few seconds. It stays while the pointer is on it.</summary>
    /// <param name="near">Any control in the window.</param>
    /// <param name="title">What happened.</param>
    /// <param name="message">More, in one sentence.</param>
    /// <param name="kind">The colour of the icon.</param>
    /// <param name="action">What it offers, such as Undo.</param>
    /// <param name="act">What the action does.</param>
    public static void Show(FrameworkElement near, string title, string? message = null, StatusKind kind = StatusKind.Neutral, string? action = null, Action? act = null)
    {
        ArgumentNullException.ThrowIfNull(near);
        ArgumentNullException.ThrowIfNull(title);
        if (near.XamlRoot is { } root) Hosts.GetValue(root, r => new Host(r)).Add(new Toast { Title = title, Message = message, Kind = kind, RequestedTheme = near.ActualTheme }, action, act);
    }

    // The messages of a window, above everything else in it.
    sealed class Host
    {
        const double Side = 16, Below = 44;

        readonly StackPanel _messages = new() { Spacing = 8 };
        readonly Popup _popup;
        readonly XamlRoot _root;

        public Host(XamlRoot root)
        {
            _root = root;
            _popup = new Popup { XamlRoot = root, Child = _messages, ShouldConstrainToRootBounds = true };
            _messages.SizeChanged += (_, _) => Place();
            root.Changed += (_, _) => Place();
        }

        void Place()
        {
            _popup.HorizontalOffset = Math.Round(_root.Size.Width - _messages.ActualWidth - Side);
            _popup.VerticalOffset = Math.Round(_root.Size.Height - _messages.ActualHeight - Below);
        }

        public void Add(Toast toast, string? action, Action? act)
        {
            _messages.Children.Add(toast);
            _popup.IsOpen = true;
            toast.Stay(() =>
            {
                _messages.Children.Remove(toast);
                _popup.IsOpen = _messages.Children.Count > 0;
            }, action, act);
        }
    }
}
