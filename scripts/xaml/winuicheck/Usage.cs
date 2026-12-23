// The README's WinUI usage, written out so the check compiles it too.
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Vaporsoft;

namespace WinUiCheck
{
    public sealed class MainWindow : Window
    {
        public MainWindow()
        {
            var bar = new VsTitleBar { Title = "Kata", Subtitle = "sensors", Mark = "仮", Look = VsChromeLook.Studio, ShowPin = true, ShowFullScreen = true };
            bar.Menu = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                Children = { new VsChromeButton { Content = "File" }, new VsChromeButton { Content = "View" } },
            };
            var root = new Grid { RowDefinitions = { new RowDefinition { Height = GridLength.Auto }, new RowDefinition() } };
            root.Children.Add(bar);
            Content = root;
            VsChrome.Attach(this, bar);
            // Or let Windows keep nothing: plain XAML keys, no snap layouts.
            _ = VsCaptionKeys.Xaml;
        }
    }
}
