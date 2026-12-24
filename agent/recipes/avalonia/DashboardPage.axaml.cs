using System.Collections.ObjectModel;
using System.ComponentModel;
using Avalonia;
using Avalonia.Threading;
using Vaporsoft;

namespace Sample;

/// <summary>Readings of the computer. Replace Measure with real ones.</summary>
public sealed class Load : INotifyPropertyChanged
{
    int _second;

    public event PropertyChangedEventHandler? PropertyChanged;

    public double Processor { get; private set; }
    public double Memory { get; private set; }
    public double Temperature { get; private set; }
    public ObservableCollection<double> ProcessorHistory { get; } = [];
    public ObservableCollection<double> MemoryHistory { get; } = [];

    public Load() { for (var i = 0; i < 60; i++) Measure(); }

    public void Measure()
    {
        _second++;
        Processor = 38 + 22 * Math.Sin(_second / 5.0) + 9 * Math.Sin(_second * 1.7);
        Memory = 61 + 3 * Math.Sin(_second / 11.0);
        Temperature = 48 + Processor / 8;
        Add(ProcessorHistory, Processor);
        Add(MemoryHistory, Memory);
        PropertyChanged?.Invoke(this, new(null)); // everything changed
    }

    static void Add(ObservableCollection<double> history, double value)
    {
        if (history.Count == 60) history.RemoveAt(0);
        history.Add(value);
    }
}

public partial class DashboardPage : AppPage
{
    readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromSeconds(1) };

    public DashboardPage()
    {
        var load = new Load();
        DataContext = load;
        _timer.Tick += (_, _) => load.Measure();
        InitializeComponent();
    }

    // Measure only while the page is in view.
    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e) { base.OnAttachedToVisualTree(e); _timer.Start(); }
    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e) { base.OnDetachedFromVisualTree(e); _timer.Stop(); }
}
