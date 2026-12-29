// What the shared checks of ../Parts.cs need from WPF.
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;

static partial class Program
{
    static IEnumerable<string> Shared(string? shots, string theme, string? only = null)
    {
        var stage = new WpfStage(shots, theme);
        // The stage never waits, so this is done when it returns, on this thread.
        new Parts(stage).Run(only).GetAwaiter().GetResult();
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
            // Of the whole window, and then the part where the element stands.
            var root = (FrameworkElement)VisualTreeHelper.GetChild(_window!, 0);
            var picture = new RenderTargetBitmap((int)root.ActualWidth, (int)root.ActualHeight, 96, 96, PixelFormats.Pbgra32);
            picture.Render(root);
            var at = element.TransformToVisual(root).Transform(new());
            var (width, height) = ((int)element.ActualWidth, (int)element.ActualHeight);
            var pixels = new byte[width * height * 4];
            picture.CopyPixels(new((int)Math.Round(at.X), (int)Math.Round(at.Y), width, height), pixels, width * 4, 0);
            return Task.FromResult((pixels, width, height));
        }

        public override Task Shoot(string name) { Program.Shoot(_window!, shots, $"parts-{name}-{theme}"); return Task.CompletedTask; }
        public override Task Key(FrameworkElement on, string key)
        {
            on.Focus();
            foreach (var kind in new[] { Keyboard.PreviewKeyDownEvent, Keyboard.KeyDownEvent })
            {
                var pressed = new KeyEventArgs(Keyboard.PrimaryDevice, PresentationSource.FromVisual(on)!, 0, Enum.Parse<Key>(key)) { RoutedEvent = kind };
                on.RaiseEvent(pressed);
                if (pressed.Handled) break;
            }
            return Settle();
        }
        public override bool Seen(FrameworkElement element) => element.IsVisible && element.ActualWidth > 0;
        public override object? Focused(FrameworkElement near) => Keyboard.FocusedElement;
        public override DependencyObject Top(FrameworkElement near) => _window!;
        public override Brush Brush(string token) => (Brush)Application.Current.FindResource("Vs.Brush." + token);
        public override Style Style(string name) => (Style)Application.Current.FindResource(name);
        public override void Fault(string what) => Faults.Add(what);
    }
}
