using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Metadata;
using Avalonia.Controls.Primitives;

namespace Vaporsoft;

[TemplatePart("PART_Frame", typeof(VsWindowFrame))]
[TemplatePart("PART_Sidebar", typeof(Border))]
public partial class AppWindow
{
    VsWindowFrame? _frame;
    Border? _sidebar;

    /// <summary>Makes a window.</summary>
    public AppWindow() => Tools.CollectionChanged += (_, _) => Share();

    /// <inheritdoc/>
    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);
        _frame = e.NameScope.Find("PART_Frame") as VsWindowFrame;
        _sidebar = e.NameScope.Find("PART_Sidebar") as Border;
        Share();
        Fold();
    }

    /// <inheritdoc/>
    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == SidebarProperty || change.Property == SidebarWidthProperty || change.Property == IsSidebarOpenProperty) Fold();
    }

    // The title bar holds the tools of the window.
    void Share()
    {
        if (_frame == null) return;
        _frame.Tools.Clear();
        _frame.Tools.AddRange(Tools);
    }

    void Fold()
    {
        if (_frame != null) _frame.SidebarWidth = Sidebar == null ? 0 : SidebarWidth;
        if (_sidebar != null) _sidebar.IsVisible = Sidebar != null && IsSidebarOpen;
    }
}
