// What the shared checks of ../Parts.cs need from WinUI 3.
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;

namespace WinUiCheck;

public partial class App
{
    sealed class WinUiStage(App app) : Stage
    {
        public override Task Open(FrameworkElement part, double width, double height) => app.Open(part, width + 40, height + 60);
        public override Task Settle() => App.Settle();
        public override async Task Pause() { await Task.Delay(20); await App.Settle(); }
        public override Task<(byte[] Pixels, int Width, int Height)> Draw(FrameworkElement element) => Drawn(element);
        public override Task Shoot(string name) => app.Shoot(app._last!.Content, "Parts-" + name);
        public override async Task Key(FrameworkElement on, string key)
        {
            ((Control)on).Focus(FocusState.Keyboard);
            await App.Settle();
            Input.Key((int)Enum.Parse<Windows.System.VirtualKey>(key));
            await App.Settle();
        }
        public override bool Seen(FrameworkElement element) => App.Seen(element);
        public override object? Focused(FrameworkElement near) => FocusManager.GetFocusedElement(near.XamlRoot);
        public override DependencyObject Top(FrameworkElement near) => VisualTreeHelper.GetOpenPopupsForXamlRoot(near.XamlRoot)[0].Child;
        public override Brush Brush(string token) => App.Brush(token);
        public override Style Style(string name) => (Style)app.Resources[name];
        public override void Fault(string what) => app.Fault(what);
    }
}
