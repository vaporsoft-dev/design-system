using System.ComponentModel;
using Vaporsoft;

namespace Sample;

public sealed record Device(string Name, string State, StatusKind Kind, int Memory, string Address, string System, string LastSeen);

public sealed class Devices : INotifyPropertyChanged
{
    readonly Device[] _all =
    [
        new("north-01", "Running", StatusKind.Ok, 6_120, "10.0.0.11", "Linux", "Now"),
        new("north-02", "Running", StatusKind.Ok, 4_480, "10.0.0.12", "Linux", "Now"),
        new("south-01", "Busy", StatusKind.Warn, 15_890, "10.0.1.11", "Windows", "Now"),
        new("south-02", "Offline", StatusKind.Danger, 0, "10.0.1.12", "Windows", "2 hours ago"),
        new("studio", "Running", StatusKind.Ok, 9_310, "10.0.2.4", "macOS", "Now"),
    ];

    public event PropertyChangedEventHandler? PropertyChanged;

    public Devices() => Selected = _all[0];

    public IEnumerable<Device> Shown => _all.Where(d => d.Name.Contains(Query, StringComparison.OrdinalIgnoreCase)).ToArray();

    public string Query
    {
        get;
        set { field = value ?? ""; Changed(nameof(Shown)); }
    } = "";

    public Device? Selected
    {
        get;
        set { field = value; Changed(nameof(Selected)); }
    }

    void Changed(string name) => PropertyChanged?.Invoke(this, new(name));
}

public sealed partial class ListDetailsPage : AppPage
{
    public ListDetailsPage()
    {
        DataContext = new Devices();
        InitializeComponent();
    }
}
