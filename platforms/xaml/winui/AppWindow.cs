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

    /// <summary>Makes a window with every property at its default.</summary>
    public AppWindow()
    {
        _frame.Bar = _bar;
        _bar.Mark = "";
        // The title bar holds the tools of the window.
        Tools.CollectionChanged += (_, _) => { _bar.Tools.Clear(); foreach (var tool in Tools) _bar.Tools.Add(tool); };
        Content = _frame;
        VsChrome.Attach(this, _bar);
        VaporsoftTheme.Follow(this);
    }

    /// <summary>The page: an <see cref="AppPage"/>, or a ContentControl that shows the current one.</summary>
    public object? Page { get => _frame.Content; set => _frame.Content = value; }

    /// <summary>What <c>{Binding}</c> in the window looks at. A window of WinUI has none of its own.</summary>
    public object? DataContext { get => _frame.DataContext; set => _frame.DataContext = value; }

    /// <summary>The title, in the bar and in the taskbar.</summary>
    public new string Title { get => base.Title; set { base.Title = value; _bar.Title = value; } }

    /// <summary>The kanji of the app, for the heading of Section.</summary>
    public string? Mark { get => _bar.Mark; set => _bar.Mark = value ?? ""; }

    /// <summary>Small text after the title, such as the document or the version.</summary>
    public string? Subtitle { get => _bar.Subtitle; set => _bar.Subtitle = value ?? ""; }

    /// <summary>A sentence under the subtitle, in the windows that show the heading of the page: Chamber and Section.</summary>
    public string? Note { get => _bar.Note; set => _bar.Note = value ?? ""; }

    /// <summary>The window keys. Auto is what the window has by itself: close alone in Bench, and all three in the others.</summary>
    public WindowKeys Keys { get => _bar.Keys; set => _bar.Keys = value; }

    /// <summary>Shows the names beside the icons in the launcher of Rack.</summary>
    public bool IsLauncherWide { get => _bar.IsLauncherWide; set => _bar.IsLauncherWide = value; }

    /// <summary>Which of the seven windows it is. System is Tray here.</summary>
    public WindowLook Look { get => _bar.Look; set => _bar.Look = value; }

    /// <summary>A MenuBar after the title.</summary>
    public object? Menu { get => _bar.Menu; set => _bar.Menu = value; }

    /// <summary>The parts of the window, such as an <see cref="AppMenu"/> or a <see cref="LockSwitch"/>, and controls of your own before the window keys.</summary>
    public ControlList Tools { get; } = [];

    /// <summary>Shows the key that keeps the window on top.</summary>
    public bool ShowPin { get => _bar.ShowPin; set => _bar.ShowPin = value; }

    /// <summary>Shows the key for full screen.</summary>
    public bool ShowFullScreen { get => _bar.ShowFullScreen; set => _bar.ShowFullScreen = value; }

    /// <summary>Shows the key that rolls the window up.</summary>
    public bool ShowCollapse { get => _bar.ShowCollapse; set => _bar.ShowCollapse = value; }

    /// <summary>Shows the key with places on the screen for the window.</summary>
    public bool ShowSnap { get => _bar.ShowSnap; set => _bar.ShowSnap = value; }

    /// <summary>Shows the key that folds the sidebar away.</summary>
    public bool ShowPanelKey { get => _bar.ShowPanelKey; set => _bar.ShowPanelKey = value; }

    /// <summary>Whether the side panel shows.</summary>
    public bool IsSidebarOpen { get => _bar.IsSidebarOpen; set => _bar.IsSidebarOpen = value; }

    /// <summary>What stands in the side panel, usually a <see cref="Vaporsoft.Sidebar"/>. For two to six pages a <see cref="ViewSwitcher"/> in Tools does the same.</summary>
    public object? Sidebar { get => _frame.Sidebar; set => _frame.Sidebar = value; }

    /// <summary>The width of the side panel with that Sidebar.</summary>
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
}

/// <summary>What an <see cref="AppWindow"/> shows. Used by it; its template lays out the parts.</summary>
public sealed partial class WindowFrame : ContentControl
{
    static DependencyProperty Slot(string name) => DependencyProperty.Register(name, typeof(object), typeof(WindowFrame), new PropertyMetadata(null));

    /// <summary>Makes an empty one.</summary>
    public WindowFrame() => DefaultStyleKey = typeof(WindowFrame);

    /// <summary>Defines the <see cref="Bar"/> property.</summary>
    public static readonly DependencyProperty BarProperty = Slot(nameof(Bar));
    /// <summary>The title bar, a <see cref="VsTitleBar"/>.</summary>
    public object? Bar { get => GetValue(BarProperty); set => SetValue(BarProperty, value); }

    /// <inheritdoc/>
    protected override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        if (Bar is VsTitleBar bar && GetTemplateChild("PART_Stage") is VsWindowStage stage && GetTemplateChild("PART_Sidebar") is UIElement side) stage.Children.Insert(stage.Children.IndexOf(side), bar);
        Fold();
    }

    // The stage goes by the width that the bar knows.
    void Fold() { if (Bar is VsTitleBar bar) bar.SidebarWidth = Sidebar == null ? 0 : SidebarWidth; }

    /// <summary>Defines the <see cref="Sidebar"/> property.</summary>
    public static readonly DependencyProperty SidebarProperty = DependencyProperty.Register(nameof(Sidebar), typeof(object), typeof(WindowFrame), new PropertyMetadata(null, (d, _) => ((WindowFrame)d).Fold()));
    /// <summary>What stands left of the page.</summary>
    public object? Sidebar { get => GetValue(SidebarProperty); set => SetValue(SidebarProperty, value); }

    /// <summary>Defines the <see cref="SidebarWidth"/> property.</summary>
    public static readonly DependencyProperty SidebarWidthProperty = DependencyProperty.Register(nameof(SidebarWidth), typeof(double), typeof(WindowFrame), new PropertyMetadata(240.0, (d, _) => ((WindowFrame)d).Fold()));
    /// <summary>The width of the sidebar.</summary>
    public double SidebarWidth { get => (double)GetValue(SidebarWidthProperty); set => SetValue(SidebarWidthProperty, value); }

    /// <summary>Defines the <see cref="StatusBar"/> property.</summary>
    public static readonly DependencyProperty StatusBarProperty = Slot(nameof(StatusBar));
    /// <summary>What stands below the page.</summary>
    public object? StatusBar { get => GetValue(StatusBarProperty); set => SetValue(StatusBarProperty, value); }
}
