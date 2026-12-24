using System.Reflection;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Headless;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Platform;
using System.Runtime.InteropServices;
using Sample;
using Avalonia.Markup.Xaml;
using Avalonia.VisualTree;

namespace Vaporsoft.Tests;

public class InspectorTests
{
    [AvaloniaFact]
    public void Inspector_snippet_fits_the_inner_width_of_a_padded_rail()
    {
        var index = typeof(InspectorTests).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>().Single(a => a.Key == "AgentIndex").Value!;
        var path = Path.Combine(Path.GetDirectoryName(index)!, "../components/Inspector/snippet.avalonia.axaml");
        // The shipped fragment inherits its default namespace from its page. Supply it on the root for XamlX.
        var markup = File.ReadAllText(path).TrimStart();
        Assert.StartsWith("<Border ", markup);
        var pane = (Border)AvaloniaRuntimeXamlLoader.Parse(markup.Insert("<Border".Length, """ xmlns="https://github.com/avaloniaui" """));
        using var stage = new Stage(new Border { Width = 288, Padding = new Thickness(12), Child = pane });
        Assert.InRange(pane.Bounds.Width, 1, 264);
    }

    static byte[] Pixels(Window window, Visual visual)
    {
        AvaloniaHeadlessPlatform.ForceRenderTimerTick(2);
        using var frame = window.CaptureRenderedFrame()!;
        var box = new Rect(visual.Bounds.Size).TransformToAABB(visual.TransformToVisual(window)!.Value);
        var rect = PixelRect.FromRect(box, window.RenderScaling);
        var bytes = new byte[rect.Width * rect.Height * 4];
        var pin = GCHandle.Alloc(bytes, GCHandleType.Pinned);
        try { frame.CopyPixels(rect, pin.AddrOfPinnedObject(), bytes.Length, rect.Width * 4); }
        finally { pin.Free(); }
        return bytes;
    }

    [AvaloniaTheory]
    [InlineData("Light", 1.0)]
    [InlineData("Dark", 1.0)]
    [InlineData("Light", 1.25)]
    [InlineData("Dark", 1.25)]
    [InlineData("Light", 1.5)]
    [InlineData("Dark", 1.5)]
    public void Exact_fields_stay_readable_selectable_and_confined(string theme, double scaling)
    {
        const string path = "devices[0].displayAdapter[1].vendorID";
        const string url = "https://example.invalid/Specs/Graphics/Adapter/RevisionB?item=MixedCASE";
        string dna = string.Concat(Enumerable.Repeat("Af093DeBc012", 10));
        var sections = new[] {
            new InspectorSection("Summary", [new("Graphics / Adapter 1", path, url), new("Graphics / Adapter 2", path, dna)]),
            new("Traits", [new("Assembly", "Color", "Blue")]), new("Attributes", [new("Board", "partNumber", "AB-12")]),
            new("Components", Enumerable.Range(1, 18).Select(i => new InspectorFact($"Device / Socket {i}", path, dna)).ToArray()),
            new("Rates", []), new("Provenance", [new("Lineage", "ParentID", "Ac-9")])
        };
        var inspector = new MetadataInspector();
        inspector.ShowSections(sections);
        var rail = new Border { Padding = new Thickness(12, 0), Child = inspector };
        var host = new Grid { ColumnDefinitions = new ColumnDefinitions("*,288") };
        var export = new Button { Content = "Export", HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Left };
        var preview = new Border { Padding = new Thickness(16), Child = new StackPanel { Spacing = 8, Children = {
            new TextBlock { Classes = { "key" }, Text = "COMPONENT PREVIEW" },
            new TextBlock { Classes = { "h3" }, TextWrapping = TextWrapping.Wrap, Text = "Graphics adapter" },
            new TextBlock { Classes = { "note" }, Text = "Revision B" }, export } } };
        host.Children.Add(preview);
        Grid.SetColumn(rail, 1); host.Children.Add(rail);
        using var warnings = new RecipeTests.Complaints();
        using var stage = new Stage(host, theme, width: 560, height: 420);
        stage.Window.Padding = default;
        stage.Window.Background = new SolidColorBrush(Stage.Token("Vs.Brush.Bg"));
        stage.Window.SetRenderScaling(scaling); Stage.Run();
        var before = Pixels(stage.Window, preview);
        var picker = inspector.GetVisualDescendants().OfType<ComboBox>().Single();
        var scroll = inspector.GetVisualDescendants().OfType<ScrollViewer>().First(v => v.Name == "Scroller");
        Assert.Equal(6, picker.ItemCount);
        var pickerBox = stage.Bounds(picker);
        for (int i = 0; i < sections.Length; ++i)
        {
            picker.SelectedIndex = i; Stage.Run();
            var rows = inspector.GetVisualDescendants().OfType<Detail>().ToArray();
            Assert.Equal(sections[i].Facts.Count, rows.Length);
            Assert.Contains(picker.GetVisualDescendants().OfType<TextBlock>(), t => t.Text == sections[i].Caption && t.IsEffectivelyVisible);
            Assert.Equal(0, scroll.Offset.X);
            Assert.Equal(pickerBox, stage.Bounds(picker));
            Assert.Equal(before, Pixels(stage.Window, preview));
        }

        picker.SelectedIndex = 0; Stage.Run();
        var row = inspector.GetVisualDescendants().OfType<Detail>().First();
        var head = stage.Part<ToggleButton>(row, "ExpanderHeader");
        Assert.Contains(head.GetVisualDescendants().OfType<TextBlock>(), t => t.Text == path && t.IsEffectivelyVisible);
        Assert.Contains(head.GetVisualDescendants().OfType<TextBlock>(), t => t.Text == url && t.TextWrapping == TextWrapping.Wrap && t.MaxLines == 2);
        stage.Focus(head); stage.Press(Key.Space);
        var expanded = row.GetVisualDescendants().OfType<SelectableTextBlock>().Where(t => t.IsEffectivelyVisible).ToArray();
        Assert.Equal(new[] { path, url }, expanded.Select(t => t.Text).ToArray());
        Assert.All(expanded, block => {
            Assert.Equal(Stage.Token("Vs.Brush.CarmineFill"), ((ISolidColorBrush)block.SelectionBrush!).Color);
            Assert.Equal(Stage.Token("Vs.Brush.OnCarmine"), ((ISolidColorBrush)block.SelectionForegroundBrush!).Color);
        });
        expanded[1].SelectAll(); Assert.Equal(url, expanded[1].SelectedText);
        var label = $"Inspector-{theme}-{Math.Round(scaling * 100)}";
        RecipeTests.Keep(stage.Window, label + "-expanded");
        Assert.All(expanded, t => {
            var r = stage.Bounds(t);
            Assert.True(r.Left >= stage.Bounds(rail).Left && r.Right <= stage.Bounds(rail).Right);
        });

        picker.SelectedIndex = 3; Stage.Run();
        scroll.Offset = new Vector(0, scroll.Extent.Height); Stage.Run();
        Assert.True(scroll.Offset.Y > 0);
        var last = inspector.GetVisualDescendants().OfType<Detail>().Last();
        var lastHead = stage.Part<ToggleButton>(last, "ExpanderHeader");
        Assert.Contains(lastHead.GetVisualDescendants().OfType<TextBlock>(), t =>
            t.Text == "Device / Socket 18" && stage.Bounds(t).Intersects(stage.Bounds(scroll)));
        stage.Focus(lastHead); stage.Press(Key.Space); Stage.Run();
        var lastValue = last.GetVisualDescendants().OfType<SelectableTextBlock>().Last();
        lastValue.SelectAll(); Assert.Equal(dna, lastValue.SelectedText);
        scroll.Offset = new Vector(0, scroll.Extent.Height); Stage.Run();
        RecipeTests.Keep(stage.Window, label + "-context");
        Assert.Equal(pickerBox, stage.Bounds(picker));
        Assert.Equal(before, Pixels(stage.Window, preview));
        // A fresh snapshot must not leave rows or full values from the previous subject on screen.
        inspector.ShowSections([new("Replacement", [new("Controller", "RevisionID", "B2")])]); Stage.Run();
        var next = Assert.Single(inspector.GetVisualDescendants().OfType<Detail>());
        Assert.Equal(0, scroll.Offset.Y);
        var fullRowLabel = next.GetVisualDescendants().OfType<TextBlock>().Single(t => t.Text == "Controller");
        stage.Click(fullRowLabel);
        Assert.Contains(next.GetVisualDescendants().OfType<SelectableTextBlock>(), t => t.Text == "B2" && t.IsEffectivelyVisible);
        inspector.ShowSections([]); Stage.Run();
        Assert.Empty(inspector.GetVisualDescendants().OfType<Detail>());
        Assert.Empty(warnings.All);
    }
}
