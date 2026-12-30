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
    readonly NavigatorBoundaryCue _cue = new();

    /// <summary>Raised once when a user successfully selects another item by pointer or keyboard.
    /// Changing the bound index or count, clamping an unavailable index, or attempting to move beyond an endpoint does not raise it.</summary>
    public event EventHandler<ItemNavigationEventArgs>? SelectionInvoked;
    ButtonBase? _before, _after;
    Border? _rail, _frame;
    StackPanel? _position;
    TextBlock? _current, _total, _digitSizer;
    bool _updating;
#if WINUI
    FocusState? _input;
#endif
    ItemNavigatorLook? _styledLook;

    partial void Made()
    {
        IsTabStop = true;
        Unloaded += (_, _) => _cue.Clear();
#if WINUI
        // A previously pointer-focused arrow can also be activated with Space/Enter.
        PreviewKeyDown += (_, _) => _input = FocusState.Keyboard;
        AddHandler(PointerPressedEvent, new PointerEventHandler((_, _) => _input = FocusState.Pointer), true);
        GotFocus += (_, e) => { if (e.OriginalSource is Control focused) _input = focused.FocusState; };
#endif
    }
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
        _cue.Attach(GetTemplateChild("PART_PreviousArrival") as Border, GetTemplateChild("PART_NextArrival") as Border);
        _styledLook = null;
        _before = GetTemplateChild("PART_Previous") as ButtonBase;
        _after = GetTemplateChild("PART_Next") as ButtonBase;
        _rail = GetTemplateChild("PART_Rail") as Border;
        _frame = GetTemplateChild("PART_PositionFrame") as Border;
        _position = GetTemplateChild("PART_Position") as StackPanel;
        _current = GetTemplateChild("PART_Current") as TextBlock;
        _digitSizer = GetTemplateChild("PART_DigitSizer") as TextBlock;
        _total = GetTemplateChild("PART_Total") as TextBlock;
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
        if (target.HasValue)
        {
#if WINUI
            _input = FocusState.Keyboard;
#endif
            Move(target.Value);
            e.Handled = true;
        }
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
        if (!IsEnabled || target < 0 || target >= ItemCount || SelectedIndex == target) return;
        Put(target);
        if (target == SelectedIndex)
        {
            _cue.Arrive(ItemCount, target);
            SelectionInvoked?.Invoke(this, new ItemNavigationEventArgs(target));
        }
    }

    void Update()
    {
        if (_updating) return;
        _updating = true;
        _cue.Clear();
        try
        {
            var current = ItemNavigation.Normalize(ItemCount, SelectedIndex);
            if (SelectedIndex != current) Put(current);
            var previous = ItemNavigation.CanPrevious(ItemCount, current);
            var next = ItemNavigation.CanNext(ItemCount, current);
#if WINUI
            var leaving = _before is { FocusState: not FocusState.Unfocused } && !previous ? _before
                : _after is { FocusState: not FocusState.Unfocused } && !next ? _after : null;
            if (leaving != null) Focus(_input ?? leaving.FocusState);
#else
            if ((_before is { IsKeyboardFocused: true } && !previous)
                || (_after is { IsKeyboardFocused: true } && !next)) Focus();
#endif
            if (_before != null) _before.IsEnabled = previous;
            if (_after != null) _after.IsEnabled = next;
            ShowLook();
            if (_current != null) _current.Text = (current + 1).ToString(System.Globalization.CultureInfo.CurrentCulture);
            if (_total != null) _total.Text = $"of {Math.Max(0, ItemCount)}";
            // Reserve the complete count in the same mono face and weight. The current numeral
            // aligns to its trailing edge, so the separator never drifts with a digit change.
            if (_digitSizer != null) _digitSizer.Text = Math.Max(0, ItemCount).ToString(System.Globalization.CultureInfo.CurrentCulture);
            var text = ItemNavigation.Position(ItemCount, current);
            if (AutomationProperties.GetItemStatus(this) != text) AutomationProperties.SetItemStatus(this, text);
            if (_position != null && AutomationProperties.GetName(_position) != text) AutomationProperties.SetName(_position, text);
        }
        finally { _updating = false; }
    }

    void ShowLook()
    {
        var framed = Look == ItemNavigatorLook.Framed;
        if (_styledLook != Look)
        {
            var style = framed ? "Vs.Button.Ghost.Icon" : "Vs.Button.Icon";
#if WINUI
            if (_before != null) VaporsoftTheme.Dress(_before, style);
            if (_after != null) VaporsoftTheme.Dress(_after, style);
#else
            _before?.SetResourceReference(StyleProperty, style);
            _after?.SetResourceReference(StyleProperty, style);
#endif
            _styledLook = Look;
        }
        if (_rail != null) _rail.BorderThickness = framed ? new Thickness(1) : default;
        if (_before != null)
        {
            Grid.SetColumn(_before, framed ? 0 : 1);
            _before.HorizontalAlignment = framed ? HorizontalAlignment.Left : HorizontalAlignment.Right;
            _before.BorderThickness = framed ? default : new Thickness(1);
        }
        if (_after != null)
        {
            _after.Margin = framed ? default : new Thickness(4, 0, 0, 0);
            _after.BorderThickness = framed ? default : new Thickness(1);
        }
        if (_frame != null)
        {
            Grid.SetColumn(_frame, framed ? 1 : 0);
            _frame.BorderThickness = framed ? new Thickness(1, 0, 1, 0) : default;
            _frame.Padding = framed ? new Thickness(8, 0, 8, 0) : default;
            // Leave a generous reading gap between the count and independent arrows.
            _frame.Margin = framed ? default : new Thickness(0, 0, 12, 0);
        }
        if (_position != null) _position.HorizontalAlignment = framed ? HorizontalAlignment.Center : HorizontalAlignment.Left;
    }
}
