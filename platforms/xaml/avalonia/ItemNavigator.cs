using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;

namespace Vaporsoft;

public partial class ItemNavigator
{
    readonly NavigatorBoundaryCue _cue = new();

    /// <summary>Raised once when a user successfully selects another item by pointer or keyboard.
    /// Changing the bound index or count, clamping an unavailable index, or attempting to move beyond an endpoint does not raise it.</summary>
    public event EventHandler<ItemNavigationEventArgs>? SelectionInvoked;
    NavigationMethod? _input;

    /// <summary>Creates a finite item navigator.</summary>
    public ItemNavigator()
    {
        AddHandler(PointerPressedEvent, (_, _) => { _input = NavigationMethod.Pointer; ShowTakeoverFocus(false); }, RoutingStrategies.Tunnel, true);
        AddHandler(LostFocusEvent, (_, _) => ShowTakeoverFocus(false), RoutingStrategies.Bubble, true);
        AddHandler(KeyDownEvent, (_, _) => _input = NavigationMethod.Directional, RoutingStrategies.Tunnel, true);
        AddHandler(GotFocusEvent, (_, e) => _input = e.NavigationMethod, RoutingStrategies.Bubble, true);
    }

    /// <inheritdoc/>
    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        ShowTakeoverFocus(false);
        _cue.Clear();
        base.OnDetachedFromVisualTree(e);
    }

    Button? _before, _after;
    Border? _rail, _frame, _takeoverFocus;

    void ShowTakeoverFocus(bool value)
    {
        if (_takeoverFocus != null) _takeoverFocus.IsVisible = value;
    }
    StackPanel? _position;
    TextBlock? _current, _total, _digitSizer;
    bool _updating;
    ItemNavigatorLook? _styledLook;

    static ItemNavigator()
    {
        FocusableProperty.OverrideDefaultValue<ItemNavigator>(true);
        LookProperty.Changed.AddClassHandler<ItemNavigator>((c, _) => c.Update());
        ItemCountProperty.Changed.AddClassHandler<ItemNavigator>((c, _) => c.Update());
        SelectedIndexProperty.Changed.AddClassHandler<ItemNavigator>((c, _) => c.Update());
    }

    /// <inheritdoc/>
    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        if (_before != null) _before.Click -= Before;
        if (_after != null) _after.Click -= After;
        base.OnApplyTemplate(e);
        _cue.Attach(e.NameScope.Find<Border>("PART_PreviousArrival"), e.NameScope.Find<Border>("PART_NextArrival"));
        _takeoverFocus = e.NameScope.Find<Border>("PART_TakeoverFocus");
        ShowTakeoverFocus(IsFocused && _input == NavigationMethod.Directional && !Classes.Contains(":focus-visible"));
        _styledLook = null;
        _before = e.NameScope.Find<Button>("PART_Previous");
        _after = e.NameScope.Find<Button>("PART_Next");
        _rail = e.NameScope.Find<Border>("PART_Rail");
        _frame = e.NameScope.Find<Border>("PART_PositionFrame");
        _position = e.NameScope.Find<StackPanel>("PART_Position");
        _current = e.NameScope.Find<TextBlock>("PART_Current");
        _digitSizer = e.NameScope.Find<TextBlock>("PART_DigitSizer");
        _total = e.NameScope.Find<TextBlock>("PART_Total");
        if (_before != null) _before.Click += Before;
        if (_after != null) _after.Click += After;
        Update();
    }

    void Before(object? sender, RoutedEventArgs e) => Move(ItemNavigation.Previous(ItemCount, SelectedIndex));
    void After(object? sender, RoutedEventArgs e) => Move(ItemNavigation.Next(ItemCount, SelectedIndex));

    /// <inheritdoc/>
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Handled || e.KeyModifiers != KeyModifiers.None || !IsEffectivelyEnabled) return;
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
            // A pointer-focused host does not regain framework focus when a navigation
            // key is pressed. Supply its normal ring without blurring it or faking Tab.
            ShowTakeoverFocus(IsFocused && !Classes.Contains(":focus-visible"));
            Move(target.Value);
            e.Handled = true;
        }
    }

    void Move(int target)
    {
        if (!IsEffectivelyEnabled || target < 0 || target >= ItemCount || SelectedIndex == target) return;
        SetCurrentValue(SelectedIndexProperty, target);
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
            if (SelectedIndex != current) SetCurrentValue(SelectedIndexProperty, current);
            var previous = ItemNavigation.CanPrevious(ItemCount, current);
            var next = ItemNavigation.CanNext(ItemCount, current);
            // When a focused arrow becomes unavailable, keep the focus within this navigator.
            var leaving = _before is { IsFocused: true } && !previous ? _before
                : _after is { IsFocused: true } && !next ? _after : null;
            if (leaving != null)
                Focus(_input ?? (leaving.Classes.Contains(":focus-visible") ? NavigationMethod.Directional : NavigationMethod.Unspecified));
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
            _before?.Classes.Set("ghost", framed);
            _after?.Classes.Set("ghost", framed);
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
            _frame.Padding = framed ? new Thickness(8, 0) : default;
            // Leave a generous reading gap between the count and independent arrows.
            _frame.Margin = framed ? default : new Thickness(0, 0, 12, 0);
        }
        if (_position != null) _position.HorizontalAlignment = framed ? HorizontalAlignment.Center : HorizontalAlignment.Left;
    }
}
