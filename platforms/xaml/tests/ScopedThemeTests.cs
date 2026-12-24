using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Markup.Xaml;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Themes.Fluent;
using Avalonia.VisualTree;

namespace Vaporsoft.Tests;

public class ScopedThemeTests
{
    [AvaloniaFact]
    public void A_scoped_range_follows_the_host_theme_without_restyling_siblings()
    {
        // Start with a plain Fluent app, not the global kit loaded for the other control tests.
        var styles = Application.Current!.Styles;
        var usualTheme = Assert.Single(styles);
        styles[0] = new FluentTheme();
        try
        {
            var uri = new Uri("avares://Tests/ScopedRangePanel.axaml");
            var panel = Assert.IsType<StackPanel>(AvaloniaXamlLoader.Load(uri));
            var range = Assert.Single(panel.Children.OfType<RangeSlider>());
            var sibling = new TextBox { Text = "Host editor" };
            using var stage = new Stage(new StackPanel { Children = { sibling, panel } }, width: 800, height: 500);

            foreach (var variant in new[] { ThemeVariant.Light, ThemeVariant.Dark, ThemeVariant.Light })
            {
                stage.Window.RequestedThemeVariant = variant;
                Stage.Run();
                Assert.Equal(variant, range.ActualThemeVariant);
                Assert.False(sibling.TryFindResource("Vs.Brush.Ink", variant, out _));
                Assert.True(range.TryFindResource("Vs.Brush.Ink", variant, out var ink));
                var expected = variant == ThemeVariant.Light ? "#07080B" : "#F2EDE6";
                Assert.Equal(Color.Parse(expected), Assert.IsAssignableFrom<ISolidColorBrush>(ink).Color);
                var knobs = range.GetVisualDescendants().OfType<RangeKnob>().ToList();
                Assert.Equal(2, knobs.Count);
                stage.Focus(knobs.Single(k => k.Name == "PART_Start"));
                double before = range.Start;
                stage.Press(Key.Right);
                Assert.Equal(before + 1, range.Start);
                stage.Focus(knobs.Single(k => k.Name == "PART_End"));
                before = range.End;
                stage.Press(Key.Left);
                Assert.Equal(before - 1, range.End);
                stage.Focus(sibling);
                Assert.Same(sibling, stage.Window.FocusManager!.GetFocusedElement());
            }
        }
        finally { styles[0] = usualTheme; }
    }
}
