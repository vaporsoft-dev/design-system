using System.Windows;
using System.Windows.Data;

namespace Vaporsoft;

public partial class AppWindow
{
    partial void Made()
    {
        UseLayoutRounding = true;
        FontSize = 13;
        MinWidth = 480;
        MinHeight = 320;
        SetResourceReference(BackgroundProperty, "Vs.Brush.Bg");
        VaporsoftTheme.Dress(this, "Vs.Window");
        VsChrome.ShareTools(this, Tools);
        // What it has in properties of its own, the chrome of the window has attached to it.
        foreach (var (own, chrome) in new[]
        {
            (LookProperty, VsChrome.LookProperty), (MarkProperty, VsChrome.MarkProperty), (SubtitleProperty, VsChrome.SubtitleProperty), (MenuProperty, VsChrome.MenuProperty),
            (SidebarProperty, VsChrome.SidebarProperty), (SidebarWidthProperty, VsChrome.SidebarWidthProperty), (IsSidebarOpenProperty, VsChrome.IsSidebarOpenProperty), (StatusBarProperty, VsChrome.FooterProperty),
            (ShowPinProperty, VsChrome.ShowPinProperty), (ShowFullScreenProperty, VsChrome.ShowFullScreenProperty), (ShowCollapseProperty, VsChrome.ShowCollapseProperty), (ShowSnapProperty, VsChrome.ShowSnapProperty),
            (ShowPanelKeyProperty, VsChrome.ShowPanelKeyProperty), (NoteProperty, VsChrome.NoteProperty), (KeysProperty, VsChrome.KeysProperty), (IsLauncherWideProperty, VsChrome.IsLauncherWideProperty),
        })
            SetBinding(chrome, new Binding { Source = this, Path = new PropertyPath(own) });
    }
}
