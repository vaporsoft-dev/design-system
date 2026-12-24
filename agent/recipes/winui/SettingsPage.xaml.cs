using Microsoft.UI.Xaml;
using Vaporsoft;

namespace Sample;

/// <summary>What the page shows and changes. Save it where your app keeps its data.</summary>
public sealed class Settings
{
    public IReadOnlyList<string> Languages { get; } = ["English", "Nederlands", "日本語"];
    public string Language { get; set; } = "English";
    public bool AutoStart { get; set; } = true;
    public IReadOnlyList<int> Intervals { get; } = [1, 2, 5, 10, 30, 60];
    public int Interval { get; set; } = 2;
    public int Unit { get; set; }
    public bool Warn { get; set; } = true;
    public double MemoryLimit { get; set; } = 90;
    public double DiskLimit { get; set; } = 80;
}

public sealed partial class SettingsPage : AppPage
{
    public SettingsPage()
    {
        DataContext = new Settings();
        InitializeComponent();
    }

    void Export(object sender, RoutedEventArgs e) => Toast.Show(this, "Exported", "readings.csv is in Documents.", StatusKind.Ok);
}
