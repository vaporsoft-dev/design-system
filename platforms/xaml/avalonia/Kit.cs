using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Runtime.CompilerServices;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Metadata;
using Avalonia.Controls.Primitives;
using Avalonia.Data;
using Avalonia.Data.Converters;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.LogicalTree;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Threading;

namespace Vaporsoft;

/// <summary>What the templates of the controls share.</summary>
public static class Kit
{
    /// <summary>The icon of a kind of message.</summary>
    public static readonly IValueConverter KindIcon = new FuncValueConverter<StatusKind, string>(k => k switch
    {
        StatusKind.Ok => "check",
        StatusKind.Warn => "warning",
        StatusKind.Danger => "error",
        StatusKind.Info => "info",
        _ => "bell",
    });

    /// <summary>The icon of an operating system.</summary>
    public static readonly IValueConverter PlatformIcon = new FuncValueConverter<Platform, string>(p => p switch { Platform.Mac => "macos", Platform.Linux => "linux", _ => "windows" });

    /// <summary>The name of an operating system.</summary>
    public static readonly IValueConverter PlatformName = new FuncValueConverter<Platform, string>(p => p switch { Platform.Mac => "macOS", Platform.Linux => "Linux", _ => "Windows" });

    /// <summary>A shortcut as it is written on this computer: Ctrl+N, or ⌘N on a Mac.</summary>
    public static readonly IValueConverter Keys = new FuncValueConverter<KeyGesture?, string?>(k => k?.ToString("p", null));

    // A value as text, in the language of the computer.
    internal static string? Write(object? value, string? format) =>
        value == null ? null : format == null ? Convert.ToString(value, CultureInfo.CurrentCulture) : string.Format(CultureInfo.CurrentCulture, format, value);

    // Gives the container of an item the part of the item that a binding names.
    internal static void Set(Control container, AvaloniaProperty property, BindingBase? binding)
    {
        if (binding != null) container.Bind(property, binding);
    }

    // The title of an item without a TitleBinding: the item itself.
    internal static void SetTitle(Control container, StyledProperty<string?> title, BindingBase? binding, object? item)
    {
        if (binding != null) container.Bind(title, binding);
        else container.SetCurrentValue(title, item?.ToString());
    }

    // A list inside a Section leaves the box to the section.
    internal static void MarkInner(StyledElement control, IPseudoClasses classes) => classes.Set(":inner", control.FindLogicalAncestorOfType<Section>() is { Boxed: true });
}

/// <summary>A row that can stand under a group heading.</summary>
internal interface IGrouped
{
    string? Group { get; }
    bool StartsGroup { set; }
}

/// <summary>Rows below each other with a line between them, and a heading where the group changes.</summary>
public sealed class Rows : StackPanel
{
    /// <summary>Defines the <see cref="Line"/> property.</summary>
    public static readonly StyledProperty<IBrush?> LineProperty = AvaloniaProperty.Register<Rows, IBrush?>(nameof(Line));
    /// <summary>The colour of the lines. Without one there are no lines.</summary>
    public IBrush? Line { get => GetValue(LineProperty); set => SetValue(LineProperty, value); }

    readonly Lines _lines;

    static Rows() => LineProperty.Changed.AddClassHandler<Rows>((r, _) =>
    {
        r.Spacing = r.Line == null ? 0 : 1;
        r._lines.InvalidateVisual();
    });

    /// <summary>Makes an empty panel.</summary>
    public Rows()
    {
        _lines = new(this) { IsHitTestVisible = false };
        VisualChildren.Add(_lines);
    }

    /// <inheritdoc/>
    protected override Size MeasureOverride(Size availableSize)
    {
        string? group = null;
        foreach (var child in Children)
        {
            if (child is not IGrouped row || !child.IsVisible) continue;
            row.StartsGroup = !string.IsNullOrEmpty(row.Group) && row.Group != group;
            group = row.Group;
        }
        return base.MeasureOverride(availableSize);
    }

    /// <inheritdoc/>
    protected override Size ArrangeOverride(Size finalSize)
    {
        var size = base.ArrangeOverride(finalSize);
        _lines.Arrange(new(size));
        _lines.InvalidateVisual();
        return size;
    }

    // A panel cannot draw, so this visual behind the rows does.
    sealed class Lines(Rows rows) : Control
    {
        public override void Render(DrawingContext context)
        {
            if (rows.Line == null) return;
            foreach (var row in rows.Children.Where(c => c.IsVisible).Skip(1))
                context.FillRectangle(rows.Line, new Rect(0, row.Bounds.Top - 1, Bounds.Width, 1));
        }
    }
}

/// <summary>Children below each other; with <see cref="Fill"/> the last one gets the height that is left.</summary>
public sealed class PageStack : Panel
{
    /// <summary>Defines the <see cref="Spacing"/> property.</summary>
    public static readonly StyledProperty<double> SpacingProperty = AvaloniaProperty.Register<PageStack, double>(nameof(Spacing));
    /// <summary>The space between the children.</summary>
    public double Spacing { get => GetValue(SpacingProperty); set => SetValue(SpacingProperty, value); }

    /// <summary>Defines the <see cref="Fill"/> property.</summary>
    public static readonly StyledProperty<bool> FillProperty = AvaloniaProperty.Register<PageStack, bool>(nameof(Fill));
    /// <summary>Whether the last child gets the height that is left.</summary>
    public bool Fill { get => GetValue(FillProperty); set => SetValue(FillProperty, value); }

    static PageStack() => AffectsMeasure<PageStack>(SpacingProperty, FillProperty);

    /// <inheritdoc/>
    protected override Size MeasureOverride(Size availableSize)
    {
        double width = 0, height = 0;
        var shown = Children.Where(c => c.IsVisible).ToArray();
        foreach (var child in shown)
        {
            var last = Fill && child == shown[^1];
            child.Measure(availableSize.WithHeight(last ? Math.Max(0, availableSize.Height - height) : double.PositiveInfinity));
            width = Math.Max(width, child.DesiredSize.Width);
            height += child.DesiredSize.Height + (child == shown[^1] ? 0 : Spacing);
        }
        return new(width, height);
    }

    /// <inheritdoc/>
    protected override Size ArrangeOverride(Size finalSize)
    {
        double top = 0;
        var shown = Children.Where(c => c.IsVisible).ToArray();
        foreach (var child in shown)
        {
            var height = Fill && child == shown[^1] ? Math.Max(0, finalSize.Height - top) : child.DesiredSize.Height;
            child.Arrange(new(0, top, finalSize.Width, height));
            top += height + Spacing;
        }
        return finalSize;
    }
}

/// <summary>Children beside each other, each in the middle of the line.</summary>
public sealed class Beside : Panel
{
    /// <summary>Defines the <see cref="Spacing"/> property.</summary>
    public static readonly StyledProperty<double> SpacingProperty = AvaloniaProperty.Register<Beside, double>(nameof(Spacing), 8);
    /// <summary>The space between the children.</summary>
    public double Spacing { get => GetValue(SpacingProperty); set => SetValue(SpacingProperty, value); }

    static Beside() => AffectsMeasure<Beside>(SpacingProperty);

    /// <inheritdoc/>
    protected override Size MeasureOverride(Size availableSize)
    {
        double width = 0, height = 0;
        foreach (var child in Children.Where(c => c.IsVisible))
        {
            if (width > 0) width += Spacing;
            child.Measure(availableSize.WithWidth(Math.Max(0, availableSize.Width - width)));
            width += child.DesiredSize.Width;
            height = Math.Max(height, child.DesiredSize.Height);
        }
        return new(width, height);
    }

    /// <inheritdoc/>
    protected override Size ArrangeOverride(Size finalSize)
    {
        double left = 0;
        foreach (var child in Children.Where(c => c.IsVisible))
        {
            var size = child.DesiredSize;
            child.Arrange(new(left, Math.Round((finalSize.Height - size.Height) / 2), size.Width, size.Height));
            left += size.Width + Spacing;
        }
        return finalSize;
    }
}

[PseudoClasses(":bare")]
public partial class PageHeader
{
    /// <summary>Makes a page header.</summary>
    public PageHeader() => Update();

    /// <inheritdoc/>
    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == KanjiProperty || change.Property == NumberProperty || change.Property == PathProperty || change.Property == DocumentIdProperty) Update();
    }

    // Only a title: the line above it goes.
    void Update() => PseudoClasses.Set(":bare", string.IsNullOrEmpty(Kanji + Number + Path + DocumentId));
}

public partial class Section
{
    // What reaches from edge to edge by itself. Anything else gets the room a row has.
    static bool IsRow(object? item) => item is SettingsRow or Detail or DetailList or Table or NotificationList or Notification or ListBox or Separator;

    /// <inheritdoc/>
    protected override bool NeedsContainerOverride(object? item, int index, out object? recycleKey)
    {
        recycleKey = null;
        return Boxed && !IsRow(item) || base.NeedsContainerOverride(item, index, out recycleKey);
    }

    /// <inheritdoc/>
    protected override Control CreateContainerForItemOverride(object? item, int index, object? recycleKey) => new ContentControl { Focusable = false };

    /// <inheritdoc/>
    protected override void PrepareContainerForItemOverride(Control container, object? item, int index)
    {
        base.PrepareContainerForItemOverride(container, item, index);
        if (container == item) return;
        container.Classes.Add("row");
        if (item is Control child) container[!IsVisibleProperty] = child[!IsVisibleProperty];
    }
}

[PseudoClasses(":expanded")]
public partial class SettingsRow
{
    static SettingsRow()
    {
        IsExpandedProperty.Changed.AddClassHandler<SettingsRow>((r, _) => r.PseudoClasses.Set(":expanded", r.IsExpanded));
        TitleProperty.Changed.AddClassHandler<SettingsRow>((r, _) => r.NameControl());
        HelpProperty.Changed.AddClassHandler<SettingsRow>((r, _) => r.NameControl());
        FocusableProperty.OverrideDefaultValue<SettingsRow>(false);
    }

    /// <summary>Makes a row.</summary>
    public SettingsRow() => Items.CollectionChanged += (_, _) => NameControl();

    // A screen reader says the title when the control gets the focus.
    void NameControl()
    {
        if (Items.OfType<Control>().FirstOrDefault(c => c is not TextBlock) is not { } control) return;
        if (!control.IsSet(AutomationProperties.NameProperty)) control[!AutomationProperties.NameProperty] = this[!TitleProperty];
        if (!control.IsSet(AutomationProperties.HelpTextProperty)) control[!AutomationProperties.HelpTextProperty] = this[!HelpProperty];
    }
}

[PseudoClasses(":heading")]
public partial class Detail : IGrouped
{
    static Detail()
    {
        FocusableProperty.OverrideDefaultValue<Detail>(false);
        ValueProperty.Changed.AddClassHandler<Detail>((d, _) => d.Write());
        FormatProperty.Changed.AddClassHandler<Detail>((d, _) => d.Write());
        GroupProperty.Changed.AddClassHandler<Detail>((d, _) => (d.Parent as Rows ?? d.GetLogicalParent() as Layoutable)?.InvalidateMeasure());
    }

    /// <summary>Defines the <see cref="ValueText"/> property.</summary>
    public static readonly DirectProperty<Detail, string?> ValueTextProperty = AvaloniaProperty.RegisterDirect<Detail, string?>(nameof(ValueText), d => d.ValueText);
    /// <summary>The value as it is written.</summary>
    public string? ValueText { get; private set => SetAndRaise(ValueTextProperty, ref field, value); }

    void Write() => ValueText = Kit.Write(Value, Format);

    bool IGrouped.StartsGroup { set => PseudoClasses.Set(":heading", value); }
}

public partial class Stat
{
    static Stat()
    {
        ValueProperty.Changed.AddClassHandler<Stat>((s, _) => s.Write());
        FormatProperty.Changed.AddClassHandler<Stat>((s, _) => s.Write());
    }

    /// <summary>Defines the <see cref="ValueText"/> property.</summary>
    public static readonly DirectProperty<Stat, string?> ValueTextProperty = AvaloniaProperty.RegisterDirect<Stat, string?>(nameof(ValueText), s => s.ValueText);
    /// <summary>The number as it is written.</summary>
    public string? ValueText { get; private set => SetAndRaise(ValueTextProperty, ref field, value); }

    void Write() => ValueText = Kit.Write(Value, Format);
}

[PseudoClasses(":inner")]
public partial class DetailList
{
    /// <inheritdoc/>
    protected override void OnAttachedToLogicalTree(LogicalTreeAttachmentEventArgs e)
    {
        base.OnAttachedToLogicalTree(e);
        Kit.MarkInner(this, PseudoClasses);
    }

    /// <inheritdoc/>
    protected override bool NeedsContainerOverride(object? item, int index, out object? recycleKey) => NeedsContainer<Detail>(item, out recycleKey);

    /// <inheritdoc/>
    protected override Control CreateContainerForItemOverride(object? item, int index, object? recycleKey) => new Detail();

    /// <inheritdoc/>
    protected override void PrepareContainerForItemOverride(Control container, object? item, int index)
    {
        if (container == item || container is not Detail row) return;
        Kit.SetTitle(row, Detail.TitleProperty, TitleBinding, item);
        Kit.Set(row, Detail.ValueProperty, ValueBinding);
        Kit.Set(row, Detail.NoteProperty, NoteBinding);
        Kit.Set(row, Detail.GroupProperty, GroupBinding);
    }
}

public partial class Sidebar
{
    /// <inheritdoc/>
    protected override bool NeedsContainerOverride(object? item, int index, out object? recycleKey) => NeedsContainer<SidebarItem>(item, out recycleKey);

    /// <inheritdoc/>
    protected override Control CreateContainerForItemOverride(object? item, int index, object? recycleKey) => new SidebarItem();

    /// <inheritdoc/>
    protected override void PrepareContainerForItemOverride(Control container, object? item, int index)
    {
        base.PrepareContainerForItemOverride(container, item, index);
        if (container == item || container is not SidebarItem row) return;
        Kit.SetTitle(row, SidebarItem.TitleProperty, TitleBinding, item);
        Kit.Set(row, SidebarItem.IconProperty, IconBinding);
        Kit.Set(row, SidebarItem.DetailProperty, DetailBinding);
        Kit.Set(row, SidebarItem.GroupProperty, GroupBinding);
    }
}

[PseudoClasses(":heading")]
public partial class SidebarItem : IGrouped
{
    static SidebarItem()
    {
        GroupProperty.Changed.AddClassHandler<SidebarItem>((i, _) => (i.GetLogicalParent() as Layoutable)?.InvalidateMeasure());
        TitleProperty.Changed.AddClassHandler<SidebarItem>((i, _) => AutomationProperties.SetName(i, i.Title));
    }

    bool IGrouped.StartsGroup { set => PseudoClasses.Set(":heading", value); }
}

public partial class Segments
{
    /// <inheritdoc/>
    protected override bool NeedsContainerOverride(object? item, int index, out object? recycleKey) => NeedsContainer<Segment>(item, out recycleKey);

    /// <inheritdoc/>
    protected override Control CreateContainerForItemOverride(object? item, int index, object? recycleKey) => new Segment();

    /// <inheritdoc/>
    protected override void PrepareContainerForItemOverride(Control container, object? item, int index)
    {
        base.PrepareContainerForItemOverride(container, item, index);
        if (container == item || container is not Segment choice) return;
        Kit.SetTitle(choice, Segment.TitleProperty, TitleBinding, item);
        Kit.Set(choice, Segment.IconProperty, IconBinding);
    }
}

public partial class Segment
{
    static Segment() => TitleProperty.Changed.AddClassHandler<Segment>((s, _) => AutomationProperties.SetName(s, s.Title));
}

[TemplatePart("PART_Choices", typeof(Segments))]
public partial class ThemeSwitch
{
    Segments? _choices;

    static ThemeSwitch() => ChoiceProperty.Changed.AddClassHandler<ThemeSwitch>((t, _) => t.Apply());

    /// <inheritdoc/>
    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        if (IsSet(ChoiceProperty)) Apply();
        else SetCurrentValue(ChoiceProperty, Application.Current?.RequestedThemeVariant?.Key switch { "Light" => ThemeChoice.Light, "Dark" => ThemeChoice.Dark, _ => ThemeChoice.System });
    }

    void Apply()
    {
        if (_choices != null) _choices.SelectedIndex = (int)Choice;
        if (Application.Current is { } app)
            app.RequestedThemeVariant = Choice switch { ThemeChoice.Light => ThemeVariant.Light, ThemeChoice.Dark => ThemeVariant.Dark, _ => ThemeVariant.Default };
    }

    /// <inheritdoc/>
    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);
        if (_choices != null) _choices.SelectionChanged -= Chosen;
        _choices = e.NameScope.Find("PART_Choices") as Segments;
        if (_choices == null) return;
        _choices.SelectedIndex = (int)Choice;
        _choices.SelectionChanged += Chosen;
    }

    void Chosen(object? sender, SelectionChangedEventArgs e)
    {
        if (_choices is { SelectedIndex: >= 0 }) SetCurrentValue(ChoiceProperty, (ThemeChoice)_choices.SelectedIndex);
    }
}

[TemplatePart("PART_ReadAll", typeof(Button))]
[PseudoClasses(":inner", ":unread")]
public partial class NotificationList
{
    /// <summary>Defines the <see cref="Unread"/> property.</summary>
    public static readonly DirectProperty<NotificationList, int> UnreadProperty = AvaloniaProperty.RegisterDirect<NotificationList, int>(nameof(Unread), l => l.Unread);
    /// <summary>How many messages are unread.</summary>
    public int Unread { get; private set => SetAndRaise(UnreadProperty, ref field, value); }

    static NotificationList() => Notification.IsReadProperty.Changed.AddClassHandler<Notification>((n, _) => n.FindLogicalAncestorOfType<NotificationList>()?.Count());

    /// <summary>Marks every message as read, and writes it back to the items.</summary>
    public void MarkAllRead()
    {
        foreach (var n in GetRealizedContainers().OfType<Notification>()) n.SetCurrentValue(Notification.IsReadProperty, true);
    }

    void Count()
    {
        Unread = GetRealizedContainers().OfType<Notification>().Count(n => !n.IsRead);
        PseudoClasses.Set(":unread", Unread > 0);
    }

    /// <inheritdoc/>
    protected override void OnAttachedToLogicalTree(LogicalTreeAttachmentEventArgs e)
    {
        base.OnAttachedToLogicalTree(e);
        Kit.MarkInner(this, PseudoClasses);
    }

    /// <inheritdoc/>
    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);
        if (e.NameScope.Find<Button>("PART_ReadAll") is { } all) all.Click += (_, _) => MarkAllRead();
    }

    /// <inheritdoc/>
    protected override bool NeedsContainerOverride(object? item, int index, out object? recycleKey) => NeedsContainer<Notification>(item, out recycleKey);

    /// <inheritdoc/>
    protected override Control CreateContainerForItemOverride(object? item, int index, object? recycleKey) => new Notification();

    /// <inheritdoc/>
    protected override void PrepareContainerForItemOverride(Control container, object? item, int index)
    {
        if (container != item && container is Notification n)
        {
            Kit.SetTitle(n, Notification.TitleProperty, TitleBinding, item);
            Kit.Set(n, Notification.MessageProperty, MessageBinding);
            Kit.Set(n, Notification.TimeProperty, TimeBinding);
            Kit.Set(n, Notification.KindProperty, KindBinding);
            Kit.Set(n, Notification.IsReadProperty, IsReadBinding);
        }
    }

    /// <inheritdoc/>
    protected override void ContainerForItemPreparedOverride(Control container, object? item, int index)
    {
        base.ContainerForItemPreparedOverride(container, item, index);
        Dispatcher.UIThread.Post(Count, DispatcherPriority.Loaded);
    }

    /// <inheritdoc/>
    protected override void ClearContainerForItemOverride(Control container)
    {
        base.ClearContainerForItemOverride(container);
        Dispatcher.UIThread.Post(Count, DispatcherPriority.Loaded);
    }
}

public partial class Toast
{
    static readonly ConditionalWeakTable<TopLevel, StackPanel> Hosts = [];

    /// <summary>Shows a message at the bottom right of the window for a few seconds. It stays while the pointer is on it.</summary>
    /// <param name="near">The window, or any control in it.</param>
    /// <param name="title">What happened.</param>
    /// <param name="message">More, in one sentence.</param>
    /// <param name="kind">The colour of the icon.</param>
    public static void Show(Visual near, string title, string? message = null, StatusKind kind = StatusKind.Neutral)
    {
        if (TopLevel.GetTopLevel(near) is not { } window || OverlayLayer.GetOverlayLayer(window) is not { } layer) return;
        if (!Hosts.TryGetValue(window, out var host))
        {
            Hosts.Add(window, host = new StackPanel { Spacing = 8 });
            Canvas.SetRight(host, 16);
            Canvas.SetBottom(host, 44);
            layer.Children.Add(host);
        }
        var toast = new Toast { Title = title, Message = message, Kind = kind };
        host.Children.Add(toast);
        // Long enough to read: four seconds, and more for more words.
        var timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(4 + (title.Length + (message?.Length ?? 0)) / 20.0) };
        timer.Tick += (_, _) =>
        {
            if (toast.IsPointerOver) return;
            timer.Stop();
            host.Children.Remove(toast);
        };
        timer.Start();
    }
}
