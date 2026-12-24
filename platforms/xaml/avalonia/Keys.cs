using System;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;

namespace Vaporsoft;

public partial class KeyCaps
{
    Panel? _keys;

    static KeyCaps()
    {
        FocusableProperty.OverrideDefaultValue<KeyCaps>(false);
        TextProperty.Changed.AddClassHandler<KeyCaps>((k, _) => k.Draw());
        LookProperty.Changed.AddClassHandler<KeyCaps>((k, _) => k.Draw());
    }

    /// <inheritdoc/>
    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        base.OnApplyTemplate(e);
        _keys = e.NameScope.Find<Panel>("PART_Keys");
        Draw();
    }

    void Draw()
    {
        AutomationProperties.SetName(this, KeyParts.Spoken(Text));
        if (_keys == null) return;
        _keys.Children.Clear();
        foreach (var part in KeyParts.Read(Text)) _keys.Children.Add(part.IsWord ? Words(part.Text!) : Cap(part));
    }

    static TextBlock Words(string text)
    {
        var words = new TextBlock { Text = text };
        AutomationProperties.SetAccessibilityView(words, AccessibilityView.Raw);
        return words;
    }

    Border Cap(KeyPart part)
    {
        var row = new Beside { Spacing = 2 };
        foreach (var icon in part.Icons) row.Children.Add(new Icon { Kind = icon, Size = 12 });
        if (part.Text != null) row.Children.Add(Words(part.Text));
        return new() { Classes = { "cap", Look == KeyLook.Cap ? "large" : Look.ToString().ToLowerInvariant() }, Child = row };
    }
}

public partial class SearchField
{
    readonly KeyCaps _hint = new() { Margin = new(0, 0, 8, 0), IsHitTestVisible = false };
    readonly Button _clear = new() { Classes = { "ghost", "icon", "small" }, Margin = new(0, 0, 1, 0), Focusable = false, Cursor = new(StandardCursorType.Arrow) };
    TopLevel? _window;

    static SearchField()
    {
        TextProperty.Changed.AddClassHandler<SearchField>((s, _) => s.Show());
        ShortcutProperty.Changed.AddClassHandler<SearchField>((s, _) => s.Show());
    }

    /// <summary>Makes an empty field.</summary>
    public SearchField()
    {
        Icon.SetLead(_clear, "close");
        ToolTip.SetTip(_clear, "Clear");
        _clear.Click += (_, _) => { Clear(); Focus(); };
        Icon.SetLead(this, "search");
        SetCurrentValue(PlaceholderTextProperty, "Search");
        AutomationProperties.SetName(this, "Search");
        SetCurrentValue(InnerRightContentProperty, new Panel { Children = { _hint, _clear }, VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center });
        Show();
    }

    void Show()
    {
        _clear.IsVisible = !string.IsNullOrEmpty(Text);
        _hint.Text = Shortcut;
        _hint.IsVisible = !_clear.IsVisible && !string.IsNullOrWhiteSpace(Shortcut);
    }

    /// <inheritdoc/>
    protected override void OnKeyDown(KeyEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        // Esc on an empty field is left to the dialog or the page around it.
        if (e.Key == Key.Escape && !string.IsNullOrEmpty(Text))
        {
            Clear();
            e.Handled = true;
        }
        else base.OnKeyDown(e);
    }

    /// <inheritdoc/>
    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        _window = TopLevel.GetTopLevel(this);
        _window?.AddHandler(KeyDownEvent, WindowKey, RoutingStrategies.Tunnel);
    }

    /// <inheritdoc/>
    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);
        _window?.RemoveHandler(KeyDownEvent, WindowKey);
        _window = null;
    }

    void WindowKey(object? sender, KeyEventArgs e)
    {
        var keys = e.KeyModifiers;
        if (e.Handled || !IsEffectivelyVisible || !IsEffectivelyEnabled || Dialog.Covers(this) || !KeyParts.Matches(Shortcut, e.Key.ToString(), e.KeySymbol,
            keys.HasFlag(KeyModifiers.Control), keys.HasFlag(KeyModifiers.Shift), keys.HasFlag(KeyModifiers.Alt), keys.HasFlag(KeyModifiers.Meta))) return;
        if (KeyParts.Types(Shortcut) && _window?.FocusManager?.GetFocusedElement() is TextBox) return;
        Focus();
        SelectAll();
        e.Handled = true;
    }
}
