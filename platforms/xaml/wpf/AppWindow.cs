using System.Windows;
using System.Windows.Controls;

namespace Vaporsoft;

public partial class AppWindow
{
    readonly ItemsControl _tools = new() { Focusable = false };

    partial void Made()
    {
        UseLayoutRounding = true;
        FontSize = 13;
        MinWidth = 480;
        MinHeight = 320;
        SetResourceReference(BackgroundProperty, "Vs.Brush.Bg");
        VsChrome.SetMark(this, null);
        _tools.ItemsPanel = new ItemsPanelTemplate(new FrameworkElementFactory(typeof(StackPanel)));
        _tools.ItemsPanel.VisualTree.SetValue(StackPanel.OrientationProperty, Orientation.Horizontal);
        _tools.ItemsSource = Tools;
        VsChrome.SetTools(this, _tools);
        Dress();
    }

    partial void Changed(DependencyPropertyChangedEventArgs e)
    {
        if (e.Property == LookProperty) Dress();
        else if (e.Property == MarkProperty) VsChrome.SetMark(this, Mark);
        else if (e.Property == SubtitleProperty) VsChrome.SetSubtitle(this, Subtitle);
        else if (e.Property == MenuProperty) VsChrome.SetTitleContent(this, Menu);
        else if (e.Property == TabsProperty) VsChrome.SetTabs(this, Tabs);
        else if (e.Property == SidebarProperty) VsChrome.SetSidebar(this, Sidebar);
        else if (e.Property == SidebarWidthProperty) VsChrome.SetSidebarWidth(this, SidebarWidth);
        else if (e.Property == StatusBarProperty) VsChrome.SetFooter(this, StatusBar);
    }

    void Dress() => VaporsoftTheme.Dress(this, Look is WindowLook.System or WindowLook.Windows ? "Vs.Window" : $"Vs.Window.{Look}");
}
