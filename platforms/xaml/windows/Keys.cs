using System;
#if WINUI
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Automation.Provider;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Windows.Foundation;
using Key = Windows.System.VirtualKey;
using KeyEventArgs = Microsoft.UI.Xaml.Input.KeyRoutedEventArgs;
using Vector = Windows.Foundation.Point;
#else
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
#endif

namespace Vaporsoft;

[TemplatePart(Name = "PART_Keys", Type = typeof(Panel))]
public partial class KeyCaps
{
    Panel? _keys;

    partial void Made() => IsTabStop = false;

    partial void Changed(DependencyPropertyChangedEventArgs e) => Draw();

    /// <inheritdoc/>
#if WINUI
    protected
#else
    public
#endif
    override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        _keys = GetTemplateChild("PART_Keys") as Panel;
        Draw();
    }

    void Draw()
    {
        AutomationProperties.SetName(this, KeyParts.Spoken(Text));
        if (_keys == null) return;
        _keys.Children.Clear();
        foreach (var part in KeyParts.Read(Text))
        {
            UIElement shown = part.IsWord ? Words(part.Text!) : Cap(part);
            // The space between two keys.
            if (_keys.Children.Count > 0) ((FrameworkElement)shown).Margin = new(4, 0, 0, 0);
            _keys.Children.Add(shown);
        }
    }

    static TextBlock Words(string text)
    {
        var words = new TextBlock { Text = text, VerticalAlignment = VerticalAlignment.Center };
#if WINUI
        AutomationProperties.SetAccessibilityView(words, AccessibilityView.Raw);
#endif
        return words;
    }

    // The box gives its text and icons their colour.
    FrameworkElement Cap(KeyPart part)
    {
        // The name stands in the corner of a large key.
        var large = Look == KeyLook.Cap;
        var row = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = large ? HorizontalAlignment.Left : HorizontalAlignment.Center, VerticalAlignment = large ? VerticalAlignment.Top : VerticalAlignment.Center };
        void Add(FrameworkElement what)
        {
            if (row.Children.Count > 0) what.Margin = new(2, 0, 0, 0);
            row.Children.Add(what);
        }
        foreach (var icon in part.Icons) Add(new Icon { Kind = icon, Size = 12 });
        if (part.Text != null) Add(Words(part.Text));
#if WINUI
        var cap = new ContentPresenter { Content = row };
#else
        var cap = new Border { Child = row };
#endif
        VaporsoftTheme.Dress(cap, $"Vs.KeyCaps.{Look}");
        return cap;
    }
}

[TemplatePart(Name = "PART_Hint", Type = typeof(KeyCaps))]
[TemplatePart(Name = "PART_Clear", Type = typeof(ButtonBase))]
public partial class SearchField
{
    KeyCaps? _hint;
    ButtonBase? _clear;
#if WINUI
    UIElement? _window;
#else
    Window? _window;
#endif

    partial void Made()
    {
        AutomationProperties.SetName(this, "Search");
#if WINUI
        PlaceholderText = "Search";
#endif
        TextChanged += (_, _) => Show();
        Loaded += (_, _) => Follow(true);
        Unloaded += (_, _) => Follow(false);
        PreviewKeyDown += (_, e) =>
        {
            // Esc on an empty field is left to the dialog or the page around it.
            if (e.Key != Key.Escape || string.IsNullOrEmpty(Text)) return;
            Text = "";
            e.Handled = true;
        };
    }

    partial void Changed(DependencyPropertyChangedEventArgs e) => Show();

    /// <inheritdoc/>
#if WINUI
    protected
#else
    public
#endif
    override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        _hint = GetTemplateChild("PART_Hint") as KeyCaps;
        _clear = GetTemplateChild("PART_Clear") as ButtonBase;
        if (_clear != null) _clear.Click += (_, _) => { Text = ""; Go(); };
        Show();
    }

    void Show()
    {
        var empty = string.IsNullOrEmpty(Text);
        if (_clear != null) _clear.Visibility = empty ? Visibility.Collapsed : Visibility.Visible;
        if (_hint == null) return;
        _hint.Text = Shortcut;
        _hint.Visibility = empty && !string.IsNullOrWhiteSpace(Shortcut) ? Visibility.Visible : Visibility.Collapsed;
    }

    // The shortcut works everywhere in the window.
    void Follow(bool on)
    {
        if (_window != null) _window.PreviewKeyDown -= WindowKey;
#if WINUI
        _window = on ? XamlRoot?.Content : null;
#else
        _window = on ? Window.GetWindow(this) : null;
#endif
        if (_window != null) _window.PreviewKeyDown += WindowKey;
    }

    void WindowKey(object sender, KeyEventArgs e)
    {
        if (e.Handled || !Reaches || Dialog.Covers(this) || !KeyParts.Matches(Shortcut, Keys.Name(e), Keys.Symbol(e), Held.Control, Held.Shift, Held.Alt, Held.Windows)) return;
        if (KeyParts.Types(Shortcut) && Typing) return;
        Go();
        SelectAll();
        e.Handled = true;
    }

#if WINUI
    bool Reaches => IsEnabled && ActualWidth > 0 && Visibility == Visibility.Visible;
    bool Typing => FocusManager.GetFocusedElement(XamlRoot) is TextBox or PasswordBox or RichEditBox;
    void Go() => Focus(FocusState.Keyboard);
#else
    bool Reaches => IsEnabled && IsVisible;
    static bool Typing => Keyboard.FocusedElement is TextBoxBase or PasswordBox;
    void Go() => Focus();
#endif
}
