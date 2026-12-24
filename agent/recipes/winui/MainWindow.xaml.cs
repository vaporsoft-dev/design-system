using Microsoft.UI.Xaml;
using Vaporsoft;

namespace Sample;

/// <summary>A page in the sidebar. It is made when it is first opened, and kept.</summary>
public sealed class Page(string group, string title, string icon, Func<UIElement> make)
{
    public string Group => group;
    public string Title => title;
    public string Icon => icon;
    public UIElement View => field ??= make();
}

public sealed partial class MainWindow : AppWindow
{
    public IReadOnlyList<Page> Pages { get; } =
    [
        new("System", "Dashboard", "gauge", () => new DashboardPage()),
        new("System", "Devices", "server", () => new ListDetailsPage()),
        new("System", "Editor", "brush", () => new EditorPage()),
        new("App", "States", "layers", () => new StatesPage()),
        new("App", "Sign in", "log-in", () => new SignInPage()),
        new("App", "Settings", "settings", () => new SettingsPage()),
    ];

    public MainWindow()
    {
        DataContext = this;
        InitializeComponent();
        Resize(1100, 720);
    }
}
