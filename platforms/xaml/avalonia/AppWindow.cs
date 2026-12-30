using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Metadata;
using Avalonia.Controls.Primitives;

namespace Vaporsoft;

[TemplatePart("PART_Frame", typeof(VsWindowFrame))]
public partial class AppWindow
{
    /// <summary>Defines <see cref="PageCornerRadius"/>.</summary>
    public static readonly StyledProperty<CornerRadius?> PageCornerRadiusProperty = VsWindowFrame.PageCornerRadiusProperty.AddOwner<AppWindow>();
    /// <summary>Optional corners for Tray's page surface, not the window's outside corners.</summary>
    public CornerRadius? PageCornerRadius { get => GetValue(PageCornerRadiusProperty); set => SetValue(PageCornerRadiusProperty, value); }

    VsWindowFrame? _frame;

    /// <summary>Makes a window.</summary>
    public AppWindow() => Tools.CollectionChanged += (_, _) => Share();

    /// <inheritdoc/>
    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);
        _frame = e.NameScope.Find("PART_Frame") as VsWindowFrame;
        Share();
    }

    // The frame gives the tools of the window their places.
    void Share()
    {
        if (_frame == null) return;
        _frame.Tools.Clear();
        _frame.Tools.AddRange(Tools);
    }
}
