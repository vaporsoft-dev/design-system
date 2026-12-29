using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;

namespace Vaporsoft;

public partial class ItemNavigator
{
    Button? _before, _after;
    TextBlock? _position;
    bool _updating;

    static ItemNavigator()
    {
        FocusableProperty.OverrideDefaultValue<ItemNavigator>(true);
        ItemCountProperty.Changed.AddClassHandler<ItemNavigator>((c, _) => c.Update());
        SelectedIndexProperty.Changed.AddClassHandler<ItemNavigator>((c, _) => c.Update());
    }

    /// <inheritdoc/>
    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        if (_before != null) _before.Click -= Before;
        if (_after != null) _after.Click -= After;
        base.OnApplyTemplate(e);
        _before = e.NameScope.Find<Button>("PART_Previous");
        _after = e.NameScope.Find<Button>("PART_Next");
        _position = e.NameScope.Find<TextBlock>("PART_Position");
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
        if (target.HasValue) { Move(target.Value); e.Handled = true; }
    }

    void Move(int target)
    {
        if (IsEffectivelyEnabled && SelectedIndex != target) SetCurrentValue(SelectedIndexProperty, target);
    }

    void Update()
    {
        if (_updating) return;
        _updating = true;
        try
        {
            var current = ItemNavigation.Normalize(ItemCount, SelectedIndex);
            if (SelectedIndex != current) SetCurrentValue(SelectedIndexProperty, current);
            var previous = ItemNavigation.CanPrevious(ItemCount, current);
            var next = ItemNavigation.CanNext(ItemCount, current);
            // When a focused arrow becomes unavailable, keep the focus within this navigator.
            if ((_before is { IsFocused: true } && !previous) || (_after is { IsFocused: true } && !next)) Focus();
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
