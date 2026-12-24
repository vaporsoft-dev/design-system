using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Metadata;
using Avalonia.Controls.Primitives;

namespace Vaporsoft;

[TemplatePart("PART_Frame", typeof(VsWindowFrame))]
public partial class AppWindow
{
    VsWindowFrame? _frame;

    static AppWindow()
    {
        LookProperty.Changed.AddClassHandler<AppWindow>((w, _) => w.Dress());
        // Tabs in the title bar have the look of the bar.
        TabsProperty.Changed.AddClassHandler<AppWindow>((_, e) => (e.NewValue as TabStrip)?.Classes.Add("vs-tabs"));
    }

    /// <inheritdoc/>
    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);
        _frame = e.NameScope.Find("PART_Frame") as VsWindowFrame;
        // A TemplateBinding does not reach what stands in a property of the frame.
        if (_frame?.Tools is ItemsControl tools) tools.ItemsSource = Tools;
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
