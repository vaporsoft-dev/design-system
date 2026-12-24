using System;
using System.Security;
#if WINUI
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Markup;
#else
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
#endif

namespace Vaporsoft;

/// <summary>Icons of your own, beside those of the package.</summary>
public static class Icons
{
    /// <summary>
    /// Adds an icon of your own, once, when the app starts: <c>Icons.Add("dice", "M4 4h16v16h-16Z")</c>. After that
    /// it works by its name like all others, in the colour of the text around it.
    /// </summary>
    /// <param name="name">Its name, in small letters and dashes. A name that is taken is refused.</param>
    /// <param name="lines">The lines, as SVG path data on a grid of 24 by 24. Keep 2 free on every side.</param>
    /// <param name="fill">Areas that are filled, on the same grid.</param>
    public static void Add(string name, string? lines, string? fill = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
#if WINUI
        var app = VaporsoftTheme.OfApp;
#else
        var app = Application.Current?.Resources;
#endif
        if (app == null) throw new InvalidOperationException("Add an icon after the app has its VaporsoftTheme.");
        var key = $"Vs.Glyph.{name}";
        if (lines == null && fill == null) throw new ArgumentException("An icon needs lines or a fill.", nameof(lines));
        // A template reads its drawing only when it shows, so a wrong one is found here.
        foreach (var path in new[] { lines, fill }) if (path != null) Read($"<Path xmlns=\"{Presentation}\" Data=\"{Data(path)}\"/>");
        // The same drawing with the stroke of each size, as the icons of the package have.
        var (thin, thick) = (Make(lines, fill, "1.5"), Make(lines, fill, "2"));
#if WINUI
        var added = app.Add(key, thin) && app.Add(key + "-16", thick);
#else
        var added = !app.Contains(key);
        if (added) (app[key], app[key + "-16"]) = (thin, thick);
#endif
        if (!added) throw new ArgumentException($"There is an icon named \"{name}\" already.", nameof(name));
    }

    const string Presentation = "http://schemas.microsoft.com/winfx/2006/xaml/presentation";

#if WINUI
    static object Read(string xaml) => XamlReader.Load(xaml);
#else
    static object Read(string xaml) => XamlReader.Parse(xaml);
#endif

    static string Data(string path) => "F1 " + SecurityElement.Escape(path);

    static ControlTemplate Make(string? lines, string? fill, string width)
    {
        var filled = fill == null ? "" : $"<Path Data=\"{Data(fill)}\" Fill=\"{{TemplateBinding Foreground}}\"/>";
        var drawn = lines == null ? "" : $"<Path Data=\"{Data(lines)}\" Stroke=\"{{TemplateBinding Foreground}}\" StrokeThickness=\"{width}\" StrokeStartLineCap=\"Square\" StrokeEndLineCap=\"Square\" StrokeLineJoin=\"Miter\" StrokeMiterLimit=\"4\"/>";
        return (ControlTemplate)Read($"<ControlTemplate xmlns=\"{Presentation}\" TargetType=\"ContentControl\"><Viewbox><Canvas Width=\"24\" Height=\"24\">{filled}{drawn}</Canvas></Viewbox></ControlTemplate>");
    }
}
