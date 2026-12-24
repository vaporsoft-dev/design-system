using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.VisualTree;

namespace Vaporsoft.Tests;

public class KeyTests
{
    static string Read(string? text) => string.Join(" | ", KeyParts.Read(text).Select(p => p.IsWord ? $"({p.Text})" : string.Join('+', p.Icons.Append(p.Text).Where(t => t != null))));

    [Theory]
    [InlineData("Ctrl Shift Z", "Ctrl | key-shift | Z")]
    [InlineData("Ctrl+Shift+Z", "Ctrl | key-shift | Z")]
    [InlineData("Ctrl++", "Ctrl | +")]
    [InlineData("+  −", "+ | −")]
    [InlineData("⌘⇧Z", "key-command | key-shift | Z")]
    [InlineData("Alt ↑↓", "Alt | arrow-up+arrow-down")]
    [InlineData("← →", "arrow-left | arrow-right")]
    [InlineData("Ctrl K or /", "Ctrl | K | (or) | /")]
    [InlineData("Right or Middle drag", "mouse-right | (or) | mouse-middle+drag")]
    [InlineData("Left click", "mouse-left+click")]
    [InlineData("Left", "arrow-left")]
    [InlineData("double-click", "mouse-left+×2")]
    [InlineData("Wheel up", "mouse-scroll-up")]
    [InlineData("Wheel", "mouse-scroll")]
    [InlineData("PgUp PgDn", "PgUp | PgDn")]
    [InlineData("Hyper Banana", "Hyper | Banana")]
    [InlineData("   ", "")]
    [InlineData(null, "")]
    public void A_shortcut_is_read_key_by_key(string? text, string expected) => Assert.Equal(expected, Read(text));

    [Fact]
    public void Every_icon_on_a_key_exists() =>
        Assert.All("↑ ↓ ← → Enter Backspace Tab Space Shift ⌘ ⌥ Wheel Mouse4 Mouse5 Middle Drag Left click Right click Wheel up Wheel down".Split(' ').SelectMany(w => KeyParts.Read(w)).SelectMany(p => p.Icons), i => Assert.True(Icons.Exists(i), i));

    [Theory]
    [InlineData("Ctrl K", "K", "k", true, false, true)]
    [InlineData("Ctrl K", "K", "k", false, false, false)]
    [InlineData("Ctrl K", "K", "K", true, true, false)]
    [InlineData("Ctrl Shift K", "K", "K", true, true, true)]
    [InlineData("/", "OemQuestion", "/", false, false, true)]
    [InlineData("/", "D7", "/", false, true, true)] // on a German keyboard
    [InlineData("Ctrl 1", "D1", "1", true, false, true)]
    [InlineData("F3", "F3", null, false, false, true)]
    [InlineData("", "K", "k", false, false, false)]
    public void Pressed_keys_match_a_shortcut(string shortcut, string key, string? symbol, bool ctrl, bool shift, bool expected) =>
        Assert.Equal(expected, KeyParts.Matches(shortcut, key, symbol, ctrl, shift, false, false));

    [AvaloniaFact]
    public void Keys_are_read_out_as_words_and_follow_the_text()
    {
        var keys = new KeyCaps { Text = "Alt ↑↓" };
        using var stage = new Stage(keys);
        Assert.Equal("Alt Up Down", AutomationProperties.GetName(keys));
        Assert.Equal(2, keys.GetVisualDescendants().OfType<Border>().Count(b => b.Classes.Contains("cap")));
        keys.Text = "Ctrl K";
        Stage.Run();
        Assert.Equal("Ctrl K", AutomationProperties.GetName(keys));
        Assert.Equal(["Ctrl", "K"], keys.GetVisualDescendants().OfType<TextBlock>().Select(t => t.Text!));
    }

    [AvaloniaTheory, InlineData(KeyLook.Key, 20), InlineData(KeyLook.Flat, 20), InlineData(KeyLook.Ink, 20), InlineData(KeyLook.Text, 20), InlineData(KeyLook.Cap, 28)]
    public void Every_shortcut_in_a_look_has_the_same_height(KeyLook look, double height)
    {
        var list = new StackPanel { Children = { new KeyCaps { Text = "K", Look = look }, new KeyCaps { Text = "Ctrl Shift ↑↓", Look = look }, new KeyCaps { Text = "Middle drag", Look = look } } };
        using var stage = new Stage(list);
        Assert.All(list.Children, k => Assert.Equal(height, k.Bounds.Height));
        Assert.All(list.GetVisualDescendants().OfType<Border>().Where(b => b.Classes.Contains("cap")), b => Assert.True(b.Child!.Bounds.Width <= b.Bounds.Width && b.Child.Bounds.Height <= b.Bounds.Height));
    }
}

public class SearchFieldTests
{
    static Button Clear(SearchField field) => field.GetVisualDescendants().OfType<Button>().Single();
    static KeyCaps Hint(SearchField field) => field.GetVisualDescendants().OfType<KeyCaps>().Single();

    [AvaloniaFact]
    public void Text_swaps_the_hint_for_a_button_that_clears()
    {
        var field = new SearchField { Shortcut = "Ctrl K" };
        using var stage = new Stage(field);
        Assert.Equal((true, false), (Hint(field).IsVisible, Clear(field).IsVisible));
        field.Text = "akira";
        Stage.Run();
        Assert.Equal((false, true), (Hint(field).IsVisible, Clear(field).IsVisible));
        stage.Click(Clear(field));
        Assert.True(string.IsNullOrEmpty(field.Text));
        Assert.True(field.IsFocused);
        Assert.Equal((true, false), (Hint(field).IsVisible, Clear(field).IsVisible));
    }

    [AvaloniaFact]
    public void Esc_clears_first_and_then_belongs_to_the_window()
    {
        var field = new SearchField { Text = "akira" };
        using var stage = new Stage(field);
        var left = 0;
        stage.Window.KeyDown += (_, e) => left += e is { Key: Key.Escape, Handled: false } ? 1 : 0;
        stage.Focus(field);
        stage.Press(Key.Escape);
        Assert.Equal((true, 0), (string.IsNullOrEmpty(field.Text), left));
        stage.Press(Key.Escape);
        Assert.Equal(1, left);
    }

    [AvaloniaFact]
    public void Its_shortcut_works_from_anywhere_but_a_letter_stays_in_another_field()
    {
        var (field, other, button) = (new SearchField { Shortcut = "Ctrl K" }, new TextBox(), new Button());
        using var stage = new Stage(new StackPanel { Children = { field, other, button } });
        stage.Focus(other);
        stage.Press(Key.K, RawInputModifiers.Control);
        Assert.True(field.IsFocused);
        field.Shortcut = "K";
        stage.Focus(other);
        stage.Press(Key.K);
        Assert.True(other.IsFocused);
        stage.Focus(button);
        stage.Press(Key.K);
        Assert.True(field.IsFocused);
        ((StackPanel)field.Parent!).Children.Remove(field);
        stage.Focus(button);
        stage.Press(Key.K);
        Assert.True(button.IsFocused);
    }
}

public class OwnIconTests
{
    [AvaloniaFact]
    public void An_icon_of_the_app_works_like_the_others()
    {
        Icons.Add("test-own", "M4 4h16v16h-16Z", "M8 8h8v8h-8Z");
        Assert.True(Icons.Exists("test-own"));
        Assert.Contains("test-own", Icons.Names);
        Assert.Contains("test-own", Icons.Search("own"));
        foreach (var theme in new[] { "Light", "Dark" })
        {
            var icon = new Icon { Kind = "test-own", Size = 48 };
            using var stage = new Stage(new Border { Child = icon, [!TextBlock.ForegroundProperty] = new Avalonia.Markup.Xaml.MarkupExtensions.DynamicResourceExtension("Vs.Brush.Ink") }, theme);
            var at = stage.Bounds(icon).Center;
            Assert.Equal(Stage.Token("Vs.Brush.Ink"), stage.Pixel(at.X, at.Y));
        }
    }

    [AvaloniaFact]
    public void A_taken_name_and_a_wrong_drawing_are_refused()
    {
        Assert.Throws<ArgumentException>(() => Icons.Add("search", "M4 4h16"));
        Assert.Throws<ArgumentException>(() => Icons.Add("test-empty", null));
        Assert.ThrowsAny<Exception>(() => Icons.Add("test-wrong", "not a path"));
        Assert.False(Icons.Exists("test-wrong"));
    }
}
