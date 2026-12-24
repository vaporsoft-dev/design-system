using System;
using Avalonia;
using Avalonia.Controls.Metadata;
using Avalonia.Controls.Primitives;

namespace Vaporsoft;

[TemplatePart("PART_Frame", typeof(VsWindowFrame))]
public partial class AppWindow
{
    VsWindowFrame? _frame;

    static AppWindow() => LookProperty.Changed.AddClassHandler<AppWindow>((w, _) => w.Dress());

    /// <inheritdoc/>
    protected override Type StyleKeyOverride => typeof(AppWindow);

    /// <inheritdoc/>
    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);
        _frame = e.NameScope.Find("PART_Frame") as VsWindowFrame;
        Dress();
    }

    void Dress()
    {
        if (_frame == null) return;
        var look = Look != WindowLook.System ? Look
            : OperatingSystem.IsMacOS() ? WindowLook.Mac
            : OperatingSystem.IsWindows() ? WindowLook.Windows
            : WindowLook.Gnome;
        _frame.Classes.Set("mac", look == WindowLook.Mac);
        _frame.Classes.Set("gnome", look == WindowLook.Gnome);
        _frame.Classes.Set("studio", look == WindowLook.Studio);
    }
}
