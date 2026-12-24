using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace Vaporsoft;

public partial class AppWindow
{
    readonly ItemsControl _tools = new() { Focusable = false };
    readonly ResourceDictionary _dark = VaporsoftTheme.ColorsOf("Dark");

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
        Tools.CollectionChanged += (_, _) => Shade();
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

    void Dress()
    {
        VaporsoftTheme.Dress(this, Look is WindowLook.System or WindowLook.Windows ? "Vs.Window" : $"Vs.Window.{Look}");
        Shade();
    }

    // The Studio bar is ink in both themes, so what stands in it takes the dark colours. The tools are
    // logical children of the window, so they don't find what the bar's template has.
    void Shade()
    {
        foreach (var tool in Tools.OfType<FrameworkElement>())
        {
            var has = tool.Resources.MergedDictionaries.Contains(_dark);
            if (Look == WindowLook.Studio && !has) tool.Resources.MergedDictionaries.Insert(0, _dark);
            else if (Look != WindowLook.Studio && has) tool.Resources.MergedDictionaries.Remove(_dark);
        }
    }
}
