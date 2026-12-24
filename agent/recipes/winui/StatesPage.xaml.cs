using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Vaporsoft;

namespace Sample;

public sealed partial class StatesPage : AppPage
{
    public StatesPage()
    {
        InitializeComponent();
        Show(this, null);
    }

    void Show(object sender, SelectionChangedEventArgs? e)
    {
        if (Shown == null) return; // the page is still being made
        for (var i = 0; i < Shown.Children.Count; i++)
            Shown.Children[i].Visibility = i == State.SelectedIndex ? Visibility.Visible : Visibility.Collapsed;
    }
}
