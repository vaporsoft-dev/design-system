using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Markup;
using Windows.Graphics;

namespace Vaporsoft;

/// <summary>
/// The window of an app: title bar, sidebar, page and status bar.
/// <para>Use it as the main window of every app. It draws the title bar and follows the chosen theme.</para>
/// <para>Do not use it for a dialog; use a ContentDialog.</para>
/// </summary>
[ContentProperty(Name = nameof(Page))]
public partial class AppWindow : Window
{
    readonly VsTitleBar _bar = new();
    readonly WindowFrame _frame = new();
    readonly StackPanel _tools = new() { Orientation = Orientation.Horizontal };

    /// <summary>Makes a window with every property at its default.</summary>
    public AppWindow()
    {
        _frame.Bar = _bar;
        _bar.Tools = _tools;
        _bar.Mark = "";
        Tools.CollectionChanged += (_, _) =>
        {
            _tools.Children.Clear();
            foreach (var tool in Tools) if (tool is UIElement element) _tools.Children.Add(element);
        };
        Content = _frame;
        Dress();
        VsChrome.Attach(this, _bar);
        VaporsoftTheme.Follow(this);
    }

    /// <summary>The page: an <see cref="AppPage"/>, or a ContentControl that shows the current one.</summary>
    public object? Page { get => _frame.Content; set => _frame.Content = value; }

    /// <summary>What <c>{Binding}</c> in the window looks at. A window of WinUI has none of its own.</summary>
    public object? DataContext { get => _frame.DataContext; set => _frame.DataContext = value; }

    /// <summary>The title, in the bar and in the taskbar.</summary>
    public new string Title { get => base.Title; set { base.Title = value; _bar.Title = value; } }

    /// <summary>The kanji on the seal in the title bar.</summary>
    public string? Mark { get => _bar.Mark; set => _bar.Mark = value ?? ""; }

    /// <summary>Small text after the title, such as the document or the version.</summary>
    public string? Subtitle { get => _bar.Subtitle; set => _bar.Subtitle = value ?? ""; }

    /// <summary>How the title bar looks. System follows the computer, which is Windows here; Studio is the ink bar of the Vaporsoft apps.</summary>
    public WindowLook Look { get; set { field = value; Dress(); } }

    /// <summary>What stands after the title, such as a MenuBar.</summary>
    public object? Menu { get => _bar.Menu; set => _bar.Menu = value; }

    /// <summary>Tabs in the title bar.</summary>
    public object? Tabs { get => _bar.Tabs; set => _bar.Tabs = value; }

    /// <summary>Buttons before the window keys.</summary>
    public ControlList Tools { get; } = [];

    /// <summary>What stands left of the page, usually a <see cref="Vaporsoft.Sidebar"/>.</summary>
    public object? Sidebar { get => _frame.Sidebar; set => _frame.Sidebar = value; }

    /// <summary>The width of the sidebar.</summary>
    public double SidebarWidth { get => _frame.SidebarWidth; set => _frame.SidebarWidth = value; }

    /// <summary>What stands below the page, usually a <see cref="Vaporsoft.StatusBar"/>.</summary>
    public object? StatusBar { get => _frame.StatusBar; set => _frame.StatusBar = value; }

    /// <summary>The title bar, for what has no property here.</summary>
    public VsTitleBar TitleBar => _bar;

    /// <summary>Sets the size of the window, in the pixels of the page.</summary>
    public void Resize(double width, double height)
    {
        void Set() { var scale = _frame.XamlRoot.RasterizationScale; AppWindow.Resize(new SizeInt32((int)(width * scale), (int)(height * scale))); }
        if (_frame.IsLoaded) Set();
        else _frame.Loaded += (_, _) => Set();
    }

    void Dress() => _bar.Look = Look switch
    {
        WindowLook.Mac => VsChromeLook.Mac,
        WindowLook.Gnome => VsChromeLook.Gnome,
        WindowLook.Studio => VsChromeLook.Studio,
        _ => VsChromeLook.Windows,
    };
}

/// <summary>What an <see cref="AppWindow"/> shows. Used by it; its template lays out the parts.</summary>
public sealed partial class WindowFrame : ContentControl
{
    static DependencyProperty Slot(string name) => DependencyProperty.Register(name, typeof(object), typeof(WindowFrame), new PropertyMetadata(null));

    /// <summary>Makes an empty one.</summary>
    public WindowFrame() => DefaultStyleKey = typeof(WindowFrame);

    /// <summary>Defines the <see cref="Bar"/> property.</summary>
    public static readonly DependencyProperty BarProperty = Slot(nameof(Bar));
    /// <summary>The title bar.</summary>
    public object? Bar { get => GetValue(BarProperty); set => SetValue(BarProperty, value); }

    /// <summary>Defines the <see cref="Sidebar"/> property.</summary>
    public static readonly DependencyProperty SidebarProperty = Slot(nameof(Sidebar));
    /// <summary>What stands left of the page.</summary>
    public object? Sidebar { get => GetValue(SidebarProperty); set => SetValue(SidebarProperty, value); }

    /// <summary>Defines the <see cref="SidebarWidth"/> property.</summary>
    public static readonly DependencyProperty SidebarWidthProperty = DependencyProperty.Register(nameof(SidebarWidth), typeof(double), typeof(WindowFrame), new PropertyMetadata(240.0));
    /// <summary>The width of the sidebar.</summary>
    public double SidebarWidth { get => (double)GetValue(SidebarWidthProperty); set => SetValue(SidebarWidthProperty, value); }

    /// <summary>Defines the <see cref="StatusBar"/> property.</summary>
    public static readonly DependencyProperty StatusBarProperty = Slot(nameof(StatusBar));
    /// <summary>What stands below the page.</summary>
    public object? StatusBar { get => GetValue(StatusBarProperty); set => SetValue(StatusBarProperty, value); }
}
