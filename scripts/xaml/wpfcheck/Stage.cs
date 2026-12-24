// What the shared checks of ../Parts.cs need from WPF.
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;

static partial class Program
{
    static IEnumerable<string> Shared(string? shots, string theme)
    {
        var stage = new WpfStage(shots, theme);
        // The stage never waits, so this is done when it returns, on this thread.
        new Parts(stage).Run().GetAwaiter().GetResult();
        stage.Close();
        return stage.Faults;
    }

    sealed class WpfStage(string? shots, string theme) : Stage
    {
        Window? _window;
        public List<string> Faults { get; } = [];

        public void Close() => _window?.Close();

        public override Task Open(FrameworkElement part, double width, double height)
        {
            Close();
            _window = Program.Open(part, width, height);
            return Task.CompletedTask;
        }

        public override Task Settle() { Program.Settle(_window!); return Task.CompletedTask; }

        public override Task Pause() { Thread.Sleep(20); return Settle(); }

        public override Task<(byte[] Pixels, int Width, int Height)> Draw(FrameworkElement element)
        {
            // A picture of the element itself would start where it stands in its parent.
            var (width, height) = ((int)Math.Round(element.ActualWidth), (int)Math.Round(element.ActualHeight));
            var paper = new DrawingVisual();
            using (var to = paper.RenderOpen()) to.DrawRectangle(new VisualBrush(element) { ViewboxUnits = BrushMappingMode.Absolute, Viewbox = new(0, 0, width, height), Stretch = Stretch.None }, null, new(0, 0, width, height));
            var picture = new RenderTargetBitmap(width, height, 96, 96, PixelFormats.Pbgra32);
            picture.Render(paper);
            var pixels = new byte[width * height * 4];
            picture.CopyPixels(pixels, width * 4, 0);
            return Task.FromResult((pixels, width, height));
        }

        public override Task Shoot(string name) { Program.Shoot(_window!, shots, $"parts-{name}-{theme}"); return Task.CompletedTask; }
        public override bool Seen(FrameworkElement element) => element.IsVisible && element.ActualWidth > 0;
        public override object? Focused(FrameworkElement near) => Keyboard.FocusedElement;
        public override DependencyObject Top(FrameworkElement near) => _window!;
        public override Brush Brush(string token) => (Brush)Application.Current.FindResource("Vs.Brush." + token);
        public override Style Style(string name) => (Style)Application.Current.FindResource(name);
        public override void Fault(string what) => Faults.Add(what);
    }
}
