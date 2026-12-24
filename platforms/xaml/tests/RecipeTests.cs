using System.Reflection;
using System.Text.Json;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Logging;
using Avalonia.Markup.Xaml;
using Avalonia.Styling;
using Avalonia.VisualTree;
using Sample;

namespace Vaporsoft.Tests;

/// <summary>What the agent guide tells people to copy: the recipes and the examples of the index.</summary>
public class RecipeTests
{
    /// <summary>Collects what Avalonia and the kit complain about: bindings that find nothing and unknown icons.</summary>
    internal sealed class Complaints : ILogSink, IDisposable
    {
        readonly ILogSink? _before = Logger.Sink;
        public List<string> All { get; } = [];
        public Complaints() => Logger.Sink = this;
        public bool IsEnabled(LogEventLevel level, string area) => level >= LogEventLevel.Warning;
        public void Log(LogEventLevel level, string area, object? source, string message) => Log(level, area, source, message, []);
        public void Log(LogEventLevel level, string area, object? source, string message, params object?[] values)
        {
            if (IsEnabled(level, area)) All.Add($"{area}: {message} [{string.Join(", ", values)}] ({source?.GetType().Name})");
        }
        public void Dispose() => Logger.Sink = _before;
    }

    // VAPORSOFT_SHOTS=folder keeps the pictures.
    internal static void Keep(Window window, string name)
    {
        AvaloniaHeadlessPlatform.ForceRenderTimerTick(2);
        using var frame = window.CaptureRenderedFrame()!;
        if (Environment.GetEnvironmentVariable("VAPORSOFT_SHOTS") is not { Length: > 0 } folder) return;
        Directory.CreateDirectory(folder);
        frame.Save(Path.Combine(folder, name + ".png"), quality: (int?)null);
    }

    [AvaloniaTheory]
    [InlineData("Light", 1100, 720)]
    [InlineData("Dark", 1100, 720)]
    [InlineData("Light", 960, 560)]
    public void Every_recipe_opens_without_a_complaint(string theme, double width, double height)
    {
        using var complaints = new Complaints();
        Application.Current!.RequestedThemeVariant = theme == "Dark" ? ThemeVariant.Dark : ThemeVariant.Light;
        var window = new MainWindow { Width = width, Height = height };
        window.Show();
        var pages = window.GetVisualDescendants().OfType<Sidebar>().Single();
        foreach (var page in window.Pages)
        {
            pages.SelectedItem = page;
            Stage.Run();
            Assert.True(page.View.IsEffectivelyVisible, $"{page.Title} is not shown");
            Assert.All(page.View.GetVisualDescendants().OfType<ScrollViewer>(), s => Assert.Equal(0, s.Offset.Y));
            Keep(window, $"{page.Title}-{theme}-{width}");
        }
        window.Close();
        Assert.True(complaints.All.Count == 0, string.Join('\n', complaints.All));
    }

    [AvaloniaFact]
    public void The_states_and_the_form_answer()
    {
        var states = new StatesPage();
        using (var stage = new Stage(states, width: 700, height: 500))
        {
            foreach (var i in Enumerable.Range(0, 4))
            {
                states.GetVisualDescendants().OfType<Segments>().Single().SelectedIndex = i;
                Stage.Run();
                Keep(stage.Window, $"state-{i}");
            }
            Assert.Contains(states.GetVisualDescendants().OfType<EmptyState>(), e => e.Title == "The server does not answer" && e.IsEffectivelyVisible);
        }
        var form = new SignInPage();
        using (var stage = new Stage(form, width: 500, height: 500))
        {
            stage.Focus(form.GetVisualDescendants().OfType<TextBox>().First());
            stage.Press(Key.Enter);
            Assert.Contains(form.GetVisualDescendants().OfType<TextBlock>(), t => t.IsEffectivelyVisible && t.Text?.StartsWith("Enter an email") == true);
            Keep(stage.Window, "sign-in-error");
        }
    }

    [AvaloniaFact]
    public void Every_example_of_the_index_loads()
    {
        var file = typeof(RecipeTests).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>().Single(a => a.Key == "AgentIndex").Value!;
        using var index = JsonDocument.Parse(File.ReadAllText(file));
        var wrong = new List<string>();
        foreach (var control in index.RootElement.GetProperty("avalonia").EnumerateArray())
        {
            var name = control.GetProperty("name").GetString();
            var example = control.GetProperty("example").GetString()!;
            // Parts such as Column and MenuItem need their parent; a property element needs its owner.
            example = name switch
            {
                "Column" => $"<vs:Table>{example}</vs:Table>",
                "LineSeries" => $"<vs:LineChart>{example}</vs:LineChart>",
                "Segment" => $"<vs:Segments>{example}</vs:Segments>",
                "SidebarItem" => $"<vs:Sidebar>{example}</vs:Sidebar>",
                "MenuItem" => $"<Menu>{example}</Menu>",
                "ContextMenu" => $"<Border>{example}</Border>",
                _ => example,
            };
            using var complaints = new Complaints();
            try
            {
                // An example is pasted into a page that has the prefix; the one of the window brings its own.
                if (!example.Contains("xmlns=")) example = $"""<Panel xmlns="https://github.com/avaloniaui" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml" xmlns:vs="urn:vaporsoft">{example}</Panel>""";
                var loaded = AvaloniaRuntimeXamlLoader.Parse(example);
                if (loaded is Window window) { window.Show(); window.Close(); }
                else using (new Stage((Control)loaded)) { }
                wrong.AddRange(complaints.All.Where(c => c.Contains("Vaporsoft:")).Select(c => $"{name}: {c}"));
            }
            catch (Exception e) { wrong.Add($"{name}: {(e.InnerException ?? e).Message}"); }
        }
        Assert.True(wrong.Count == 0, string.Join('\n', wrong));
    }
}
