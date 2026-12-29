using System;
#if WINUI
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Input;
using Key = Windows.System.VirtualKey;
using KeyEventArgs = Microsoft.UI.Xaml.Input.KeyRoutedEventArgs;
#else
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
#endif

namespace Vaporsoft;

public partial class ItemNavigator
{
    ButtonBase? _before, _after;
    TextBlock? _position;
    bool _updating;

    partial void Made() { IsTabStop = true; }
    partial void Changed(DependencyPropertyChangedEventArgs e) => Update();

    /// <inheritdoc/>
#if WINUI
    protected
#else
    public
#endif
    override void OnApplyTemplate()
    {
        if (_before != null) _before.Click -= Before;
        if (_after != null) _after.Click -= After;
        base.OnApplyTemplate();
        _before = GetTemplateChild("PART_Previous") as ButtonBase;
        _after = GetTemplateChild("PART_Next") as ButtonBase;
        _position = GetTemplateChild("PART_Position") as TextBlock;
        if (_before != null) _before.Click += Before;
        if (_after != null) _after.Click += After;
        Update();
    }

    void Before(object sender, RoutedEventArgs e) => Move(ItemNavigation.Previous(ItemCount, SelectedIndex));
    void After(object sender, RoutedEventArgs e) => Move(ItemNavigation.Next(ItemCount, SelectedIndex));

    /// <inheritdoc/>
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Handled || !IsEnabled) return;
#if WINUI
        foreach (var key in new[] { Key.Control, Key.Menu, Key.Shift, Key.LeftWindows, Key.RightWindows })
            if ((Microsoft.UI.Input.InputKeyboardSource.GetKeyStateForCurrentThread(key) & Windows.UI.Core.CoreVirtualKeyStates.Down) != 0) return;
#else
        if (Keyboard.Modifiers != ModifierKeys.None) return;
#endif
        int? target = e.Key switch
        {
            Key.Left => ItemNavigation.Previous(ItemCount, SelectedIndex),
            Key.Right => ItemNavigation.Next(ItemCount, SelectedIndex),
            Key.Home => ItemNavigation.Normalize(ItemCount, 0),
            Key.End => ItemNavigation.Normalize(ItemCount, int.MaxValue),
            _ => null,
        };
        if (target.HasValue) { Move(target.Value); e.Handled = true; }
    }

    void Put(int index)
    {
#if WINUI
        SetValue(SelectedIndexProperty, index);
#else
        SetCurrentValue(SelectedIndexProperty, index);
#endif
    }

    void Move(int target)
    {
        if (IsEnabled && SelectedIndex != target) Put(target);
    }

    void Update()
    {
        if (_updating) return;
        _updating = true;
        try
        {
            var current = ItemNavigation.Normalize(ItemCount, SelectedIndex);
            if (SelectedIndex != current) Put(current);
            var previous = ItemNavigation.CanPrevious(ItemCount, current);
            var next = ItemNavigation.CanNext(ItemCount, current);
#if WINUI
            if ((_before is { FocusState: not FocusState.Unfocused } && !previous)
                || (_after is { FocusState: not FocusState.Unfocused } && !next)) Focus(FocusState.Programmatic);
#else
            if ((_before is { IsKeyboardFocused: true } && !previous)
                || (_after is { IsKeyboardFocused: true } && !next)) Focus();
#endif
            if (_before != null) _before.IsEnabled = previous;
            if (_after != null) _after.IsEnabled = next;
            if (_position != null)
            {
                var text = ItemNavigation.Position(ItemCount, current);
                if (_position.Text != text)
                {
                    _position.Text = text;
                    AutomationProperties.SetName(_position, text);
                }
            }
        }
        finally { _updating = false; }
    }
}
