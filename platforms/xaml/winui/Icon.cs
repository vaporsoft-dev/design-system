using System;
using System.Diagnostics;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;

namespace Vaporsoft;

/// <summary>
/// An icon by name, in the colour of the text around it: <c>&lt;vs:Icon Kind="search"/&gt;</c>.
/// File types, folders, places and apps have a prefix: file/pdf, folder/music, place/trash, app/akira-win.
/// </summary>
public sealed partial class Icon : ContentControl
{
    /// <summary>Defines the <see cref="Kind"/> property.</summary>
    public static readonly DependencyProperty KindProperty = DependencyProperty.Register(
        nameof(Kind), typeof(string), typeof(Icon), new PropertyMetadata(null, (d, _) => ((Icon)d).Load()));

    /// <summary>Defines the <see cref="Size"/> property.</summary>
    public static readonly DependencyProperty SizeProperty = DependencyProperty.Register(
        nameof(Size), typeof(double), typeof(Icon), new PropertyMetadata(16.0, (d, _) => ((Icon)d).Load()));

    /// <summary>Makes an icon without a name.</summary>
    public Icon()
    {
        IsTabStop = false;
        VerticalAlignment = VerticalAlignment.Center;
        ActualThemeChanged += (_, _) => Load();
        // Until it is on screen it does not know its theme.
        Loaded += (_, _) => Load();
        Load();
    }

    /// <summary>The name of the icon, such as search. An unknown name draws a crossed box and writes a message to the trace output.</summary>
    public string? Kind { get => (string?)GetValue(KindProperty); set => SetValue(KindProperty, value); }

    /// <summary>Its width and height. Up to 20 it uses the drawing made for 16 pixels.</summary>
    public double Size { get => (double)GetValue(SizeProperty); set => SetValue(SizeProperty, value); }

    /// <summary>Defines the Lead property.</summary>
    public static readonly DependencyProperty LeadProperty = DependencyProperty.RegisterAttached("Lead", typeof(string), typeof(Icon), new PropertyMetadata(null, OnLead));
    /// <summary>The name of an icon before the text of a button, a menu line or a text field. A button with only an icon is square; its tooltip is also its accessible name.</summary>
    public static string? GetLead(DependencyObject element) => (string?)element?.GetValue(LeadProperty);
    /// <summary>The name of an icon before the text of a button, a menu line or a text field. A button with only an icon is square; its tooltip is also its accessible name.</summary>
    public static void SetLead(DependencyObject element, string? value) => element?.SetValue(LeadProperty, value);

    static void OnLead(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not ButtonBase button) return;
        button.Loaded -= Square;
        button.Loaded += Square;
    }

    static void Square(object sender, RoutedEventArgs e)
    {
        var button = (ButtonBase)sender;
        if (button.Content != null || string.IsNullOrEmpty(GetLead(button))) return;
        button.Padding = new Thickness(0);
        button.MinWidth = 0;
        button.Width = button.Height;
        if (ToolTipService.GetToolTip(button) is string name && string.IsNullOrEmpty(AutomationProperties.GetName(button))) AutomationProperties.SetName(button, name);
    }

    void Load()
    {
        Width = Height = Size;
        if (string.IsNullOrEmpty(Kind)) { Template = null; return; }
        var drawing = VaporsoftTheme.Drawing(Key(Kind, Size), ActualTheme);
        if (drawing == null && IsLoaded) Trace.TraceWarning($"Vaporsoft: there is no icon named \"{Kind}\". The names are in agent/index.json of the design system.");
        drawing ??= Application.Current?.Resources.TryGetValue("Vs.Icon.Unknown", out var unknown) == true ? unknown as ControlTemplate : null;
        if (Template != drawing) Template = drawing;
    }

    static string Key(string kind, double size)
    {
        var slash = kind.IndexOf('/', StringComparison.Ordinal);
        var set = slash < 0 ? "Glyph" : char.ToUpperInvariant(kind[0]) + kind[1..slash];
        var small = size <= 20 ? "-16" : set is "File" or "Folder" or "Place" && size <= 40 ? "-32" : "";
        return $"Vs.{set}.{kind[(slash + 1)..]}{small}";
    }
}
