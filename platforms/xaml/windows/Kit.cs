using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Globalization;
using System.Linq;
#if WINUI
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Media;
#else
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
#endif

namespace Vaporsoft;

/// <summary>What the controls and their templates share.</summary>
internal static class Kit
{
    public static UIElement[] Shown(UIElementCollection children) => [.. children.Cast<UIElement>().Where(c => c is { Visibility: Visibility.Visible })];

    public static void Remeasure(DependencyObject d, DependencyPropertyChangedEventArgs e) => ((UIElement)d).InvalidateMeasure();

    /// <summary>A property that a control sets for its own template.</summary>
    public static DependencyProperty State<T>(string name, bool at = false) => DependencyProperty.Register(name, typeof(bool), typeof(T), new PropertyMetadata(at));

    // Gives the container of an item the part of the item that a binding names.
    public static void Set(FrameworkElement container, DependencyProperty property,
#if WINUI
        Binding? binding)
#else
        BindingBase? binding)
#endif
    {
        if (binding != null) container.SetBinding(property, binding);
    }

    // The title of an item without a TitleBinding: the item itself.
    public static void SetTitle(FrameworkElement container, DependencyProperty title,
#if WINUI
        Binding? binding, object? item)
#else
        BindingBase? binding, object? item)
#endif
    {
        if (binding != null) container.SetBinding(title, binding);
        else container.SetValue(title, item?.ToString());
    }

    /// <summary>A value as text, in the language of the computer.</summary>
    public static string? Write(object? value, string? format) =>
        value == null ? null : format == null ? Convert.ToString(value, CultureInfo.CurrentCulture) : string.Format(CultureInfo.CurrentCulture, format, value);

    /// <summary>Sets a value and keeps the binding, which writes it back.</summary>
    public static void Write(DependencyObject o, DependencyProperty property, object? value) =>
#if WINUI
        o.SetValue(property, value);
#else
        o.SetCurrentValue(property, value);
#endif

    public static T? Above<T>(DependencyObject? o) where T : class
    {
        while (o != null)
        {
            o = VisualTreeHelper.GetParent(o);
            if (o is T found) return found;
        }
        return null;
    }

    /// <summary>Whether the control stands in a section, which draws the box around it.</summary>
    public static bool IsInner(DependencyObject o) => Above<Section>(o) is { Boxed: true };

    public static void NameBy(FrameworkElement control, DependencyProperty property, FrameworkElement source, string path)
    {
        if (control.ReadLocalValue(property) == DependencyProperty.UnsetValue)
            control.SetBinding(property, new Binding { TargetNullValue = "", Source = source, Path = new PropertyPath(path) });
    }

    public static IEnumerable<T> Containers<T>(ItemsControl list) where T : class
    {
        for (var i = 0; i < list.Items.Count; i++)
#if WINUI
            if (list.ContainerFromIndex(i) is T container) yield return container;
#else
            if (list.ItemContainerGenerator.ContainerFromIndex(i) is T container) yield return container;
#endif
    }

#if !WINUI
    /// <summary>The logical children of a control and what its other properties hold.</summary>
    public static IEnumerator Children(DependencyObject owner, IEnumerator? own, object?[] held)
    {
        while (own?.MoveNext() == true) yield return own.Current;
        foreach (var o in held) if (IsOf(o, owner)) yield return o;
    }
    public static bool IsOf(object? o, DependencyObject owner) => o is DependencyObject child && LogicalTreeHelper.GetParent(child) == owner;
    public static bool IsFree(object? o) => o is DependencyObject child && LogicalTreeHelper.GetParent(child) == null;
#endif
}

/// <summary>Controls written one after the other in XAML.</summary>
#if WINUI
public sealed partial class ControlList : ObservableCollection<object>;
#else
public sealed class ControlList : ObservableCollection<object>
{
    readonly Action<object> _add, _remove;

    internal ControlList(Action<object> add, Action<object> remove) => (_add, _remove) = (add, remove);

    /// <inheritdoc/>
    protected override void InsertItem(int index, object item)
    {
        _add(item);
        base.InsertItem(index, item);
    }

    /// <inheritdoc/>
    protected override void SetItem(int index, object item)
    {
        _remove(this[index]);
        _add(item);
        base.SetItem(index, item);
    }

    /// <inheritdoc/>
    protected override void RemoveItem(int index)
    {
        _remove(this[index]);
        base.RemoveItem(index);
    }

    /// <inheritdoc/>
    protected override void ClearItems()
    {
        foreach (var item in this) _remove(item);
        base.ClearItems();
    }
}
#endif

/// <summary>What a <see cref="KitConverter"/> makes of a value.</summary>
public enum KitConversion
{
    /// <summary>Visible, or collapsed for nothing: null, no text, false or 0.</summary>
    Shown,
    /// <summary>Visible for nothing, collapsed for the rest.</summary>
    Hidden,
    /// <summary>Text in the capitals of the language.</summary>
    Capitals,
    /// <summary>The icon of a kind of message.</summary>
    KindIcon,
    /// <summary>The icon of an operating system.</summary>
    PlatformIcon,
    /// <summary>The name of an operating system.</summary>
    PlatformName,
    /// <summary>An icon for a name, and anything else as it is.</summary>
    Icon,
}

/// <summary>The conversions the templates use.</summary>
public sealed partial class KitConverter : IValueConverter
{
#if !WINUI
    /// <summary>Visible, or collapsed for nothing: null, no text, false or 0.</summary>
    public static readonly KitConverter Shown = new() { To = KitConversion.Shown };
    /// <summary>Visible for nothing, collapsed for the rest.</summary>
    public static readonly KitConverter Hidden = new() { To = KitConversion.Hidden };
    /// <summary>Text in the capitals of the language.</summary>
    public static readonly KitConverter Capitals = new() { To = KitConversion.Capitals };
    /// <summary>The icon of a kind of message.</summary>
    public static readonly KitConverter KindIcon = new() { To = KitConversion.KindIcon };
    /// <summary>The icon of an operating system.</summary>
    public static readonly KitConverter PlatformIcon = new() { To = KitConversion.PlatformIcon };
    /// <summary>The name of an operating system.</summary>
    public static readonly KitConverter PlatformName = new() { To = KitConversion.PlatformName };
    /// <summary>An icon for a name, and anything else as it is.</summary>
    public static readonly KitConverter Icon = new() { To = KitConversion.Icon };
#endif

    /// <summary>What it makes of a value.</summary>
    public KitConversion To { get; set; }

    static bool IsNothing(object? value) => value is null or "" or false or 0;

    object? Convert(object? value) => To switch
    {
        KitConversion.Shown => IsNothing(value) ? Visibility.Collapsed : Visibility.Visible,
        KitConversion.Hidden => IsNothing(value) ? Visibility.Visible : Visibility.Collapsed,
        KitConversion.Capitals => value is string s ? s.ToUpper(CultureInfo.CurrentCulture) : value,
        KitConversion.KindIcon => value switch { StatusKind.Ok => "check", StatusKind.Warn => "warning", StatusKind.Danger => "error", StatusKind.Info => "info", _ => "bell" },
        KitConversion.PlatformIcon => value switch { Platform.Mac => "macos", Platform.Linux => "linux", _ => "windows" },
        KitConversion.PlatformName => value switch { Platform.Mac => "macOS", Platform.Linux => "Linux", _ => "Windows" },
        KitConversion.Icon => value is string { Length: > 0 } name ? new Icon { Kind = name } : value,
        _ => value,
    };

#if WINUI
    /// <inheritdoc/>
    public object? Convert(object? value, Type targetType, object? parameter, string language) => Convert(value);
    /// <inheritdoc/>
    public object ConvertBack(object value, Type targetType, object parameter, string language) => throw new NotSupportedException();
#else
    /// <inheritdoc/>
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture) => Convert(value);
    /// <inheritdoc/>
    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => throw new NotSupportedException();
#endif
}

#if WINUI
public partial class StatusBar
{
    partial void Changed(DependencyPropertyChangedEventArgs e)
    {
        if (e.Property == LookProperty) Style = Application.Current.Resources[Look == StatusBarLook.Bar ? "Vs.StatusBar" : $"Vs.StatusBar.{Look}"] as Style;
    }
}
#endif
