using System;
using System.Collections.Specialized;
using System.Linq;
#if WINUI
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Data;
#else
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Documents;
#endif

namespace Vaporsoft;

public partial class PageHeader
{
    /// <summary>Defines the <see cref="HasLine"/> property.</summary>
    public static readonly DependencyProperty HasLineProperty = Kit.State<PageHeader>(nameof(HasLine));
    /// <summary>Whether there is more than a title, so the line above it shows.</summary>
    public bool HasLine => (bool)GetValue(HasLineProperty);

    partial void Changed(DependencyPropertyChangedEventArgs e) => SetValue(HasLineProperty, !string.IsNullOrEmpty(Kanji + Number + Path + DocumentId));
}

#if !WINUI
public partial class Caption
{
    // In WPF a control takes its font from the control it was written in, not from the caption it stands in.
    /// <inheritdoc/>
    protected override void PrepareContainerForItemOverride(DependencyObject element, object item)
    {
        base.PrepareContainerForItemOverride(element, item);
        if (element is not (Status or TextBlock { Style: null })) return;
        var text = (FrameworkElement)element;
        if (text.ReadLocalValue(TextElement.ForegroundProperty) == DependencyProperty.UnsetValue) text.SetResourceReference(TextElement.ForegroundProperty, "Vs.Brush.Mute");
        if (text.ReadLocalValue(TextElement.FontFamilyProperty) == DependencyProperty.UnsetValue) text.SetResourceReference(TextElement.FontFamilyProperty, "Vs.Font.Mono");
        if (text.ReadLocalValue(TextElement.FontSizeProperty) == DependencyProperty.UnsetValue) text.SetValue(TextElement.FontSizeProperty, 11.0);
    }
}
#endif

public partial class Section
{
    // What reaches from edge to edge by itself. Anything else gets the room a row has.
    static bool IsRow(object? item) => item is SettingsRow or Detail or DetailList or Table or NotificationList or Notification or ListBox
#if WINUI
        or ListView or Microsoft.UI.Xaml.Shapes.Rectangle;
#else
        or Separator;
#endif

    /// <inheritdoc/>
    protected override bool IsItemItsOwnContainerOverride(object item) => !(Boxed && !IsRow(item)) && base.IsItemItsOwnContainerOverride(item);

    /// <inheritdoc/>
    protected override DependencyObject GetContainerForItemOverride() => Boxed ? new SectionRow() : base.GetContainerForItemOverride();

    /// <inheritdoc/>
    protected override void PrepareContainerForItemOverride(DependencyObject element, object item)
    {
        base.PrepareContainerForItemOverride(element, item);
        if (element is not SectionRow row) return;
        row.Content = item;
        if (item is UIElement child) row.SetBinding(VisibilityProperty, new Binding { Source = child, Path = new PropertyPath(nameof(Visibility)) });
    }
}

/// <summary>What a <see cref="Section"/> puts round a control that is not a row.</summary>
public sealed partial class SectionRow : ContentControl
{
    /// <summary>Makes one.</summary>
    public SectionRow() => DefaultStyleKey = typeof(SectionRow);
}

public partial class SettingsRow
{
    // The row names its control: a screen reader says the title when the control gets the focus.
    /// <inheritdoc/>
#if WINUI
    protected override void OnItemsChanged(object e)
#else
    protected override void OnItemsChanged(NotifyCollectionChangedEventArgs e)
#endif
    {
        base.OnItemsChanged(e);
        if (Items.OfType<FrameworkElement>().FirstOrDefault(c => c is not TextBlock) is not { } control) return;
        Kit.NameBy(control, AutomationProperties.NameProperty, this, nameof(Title));
        Kit.NameBy(control, AutomationProperties.HelpTextProperty, this, nameof(Help));
    }
}

public partial class Detail : IGrouped
{
    /// <summary>Defines the <see cref="StartsGroup"/> property.</summary>
    public static readonly DependencyProperty StartsGroupProperty = Kit.State<Detail>(nameof(StartsGroup));
    /// <summary>Whether the heading of the group shows above the row.</summary>
    public bool StartsGroup => (bool)GetValue(StartsGroupProperty);
    bool IGrouped.StartsGroup { set => SetValue(StartsGroupProperty, value); }

    partial void Changed(DependencyPropertyChangedEventArgs e)
    {
        if (e.Property == GroupProperty) Kit.Above<Rows>(this)?.InvalidateMeasure();
        if (e.Property == ValueProperty || e.Property == FormatProperty) SetValue(ValueTextProperty, Kit.Write(Value, Format));
    }

    /// <summary>Defines the <see cref="ValueText"/> property.</summary>
    public static readonly DependencyProperty ValueTextProperty = DependencyProperty.Register(nameof(ValueText), typeof(string), typeof(Detail), new PropertyMetadata(null));
    /// <summary>The value as it is written.</summary>
    public string? ValueText => (string?)GetValue(ValueTextProperty);
}

public partial class Stat
{
    partial void Changed(DependencyPropertyChangedEventArgs e)
    {
        if (e.Property == ValueProperty || e.Property == FormatProperty) SetValue(ValueTextProperty, Kit.Write(Value, Format));
    }

    /// <summary>Defines the <see cref="ValueText"/> property.</summary>
    public static readonly DependencyProperty ValueTextProperty = DependencyProperty.Register(nameof(ValueText), typeof(string), typeof(Stat), new PropertyMetadata(null));
    /// <summary>The number as it is written.</summary>
    public string? ValueText => (string?)GetValue(ValueTextProperty);
}

public partial class DetailList
{
    /// <summary>Defines the <see cref="IsInner"/> property.</summary>
    public static readonly DependencyProperty IsInnerProperty = Kit.State<DetailList>(nameof(IsInner));
    /// <summary>Whether it stands in a section, which has the box.</summary>
    public bool IsInner => (bool)GetValue(IsInnerProperty);

    partial void Made() => Loaded += (_, _) => SetValue(IsInnerProperty, Kit.IsInner(this));

    /// <inheritdoc/>
    protected override bool IsItemItsOwnContainerOverride(object item) => item is Detail;

    /// <inheritdoc/>
    protected override DependencyObject GetContainerForItemOverride() => new Detail();

    /// <inheritdoc/>
    protected override void PrepareContainerForItemOverride(DependencyObject element, object item)
    {
        if (ReferenceEquals(element, item) || element is not Detail row) return;
        // The base would show the item itself as the content.
        row.DataContext = item;
        Kit.SetTitle(row, Detail.TitleProperty, TitleBinding, item);
        Kit.Set(row, Detail.ValueProperty, ValueBinding);
        Kit.Set(row, Detail.NoteProperty, NoteBinding);
        Kit.Set(row, Detail.GroupProperty, GroupBinding);
    }
}

public partial class Sidebar
{
    partial void Made() => Loaded += (_, _) => Choice.Keep(this);

    /// <inheritdoc/>
    protected override bool IsItemItsOwnContainerOverride(object item) => item is SidebarItem;

    /// <inheritdoc/>
    protected override DependencyObject GetContainerForItemOverride() => new SidebarItem();

    /// <inheritdoc/>
    protected override void PrepareContainerForItemOverride(DependencyObject element, object item)
    {
        base.PrepareContainerForItemOverride(element, item);
        if (ReferenceEquals(element, item) || element is not SidebarItem row) return;
        Kit.SetTitle(row, SidebarItem.TitleProperty, TitleBinding, item);
        Kit.Set(row, SidebarItem.IconProperty, IconBinding);
        Kit.Set(row, SidebarItem.DetailProperty, DetailBinding);
        Kit.Set(row, SidebarItem.GroupProperty, GroupBinding);
    }
}

public partial class SidebarItem : IGrouped
{
    /// <summary>Defines the <see cref="StartsGroup"/> property.</summary>
    public static readonly DependencyProperty StartsGroupProperty = Kit.State<SidebarItem>(nameof(StartsGroup));
    /// <summary>Whether the heading of the group shows above the item.</summary>
    public bool StartsGroup => (bool)GetValue(StartsGroupProperty);
    bool IGrouped.StartsGroup { set => SetValue(StartsGroupProperty, value); }

    partial void Changed(DependencyPropertyChangedEventArgs e)
    {
        if (e.Property == GroupProperty) Kit.Above<Rows>(this)?.InvalidateMeasure();
        if (e.Property == TitleProperty) AutomationProperties.SetName(this, Title ?? "");
    }
}

/// <summary>A list in which something is always chosen.</summary>
static class Choice
{
    public static void Keep(Selector list)
    {
        if (list.SelectedIndex < 0 && list.Items.Count > 0) Kit.Write(list, Selector.SelectedIndexProperty, 0);
        list.SelectionChanged -= Again;
        list.SelectionChanged += Again;
    }

    static void Again(object sender, SelectionChangedEventArgs e)
    {
        var list = (Selector)sender;
#if !WINUI
        if (e.OriginalSource != sender) return; // from a list inside this one
#endif
        if (list.SelectedIndex >= 0 || list.Items.Count == 0 || e.RemovedItems.Count == 0) return;
        var again = list.Items.IndexOf(e.RemovedItems[0]);
        if (again >= 0) Kit.Write(list, Selector.SelectedIndexProperty, again);
    }
}

public partial class Segments
{
    partial void Made() => Loaded += (_, _) => Choice.Keep(this);

    /// <inheritdoc/>
    protected override bool IsItemItsOwnContainerOverride(object item) => item is Segment;

    /// <inheritdoc/>
    protected override DependencyObject GetContainerForItemOverride() => new Segment();

    /// <inheritdoc/>
    protected override void PrepareContainerForItemOverride(DependencyObject element, object item)
    {
        base.PrepareContainerForItemOverride(element, item);
        if (ReferenceEquals(element, item) || element is not Segment choice) return;
        Kit.SetTitle(choice, Segment.TitleProperty, TitleBinding, item);
        Kit.Set(choice, Segment.IconProperty, IconBinding);
    }
}

public partial class Segment
{
    /// <summary>Defines the <see cref="ShowsTitle"/> property.</summary>
    public static readonly DependencyProperty ShowsTitleProperty = Kit.State<Segment>(nameof(ShowsTitle), true);
    /// <summary>Whether the text shows. Without it the title is only the accessible name.</summary>
    public bool ShowsTitle { get => (bool)GetValue(ShowsTitleProperty); set => SetValue(ShowsTitleProperty, value); }

    partial void Changed(DependencyPropertyChangedEventArgs e)
    {
        if (e.Property == TitleProperty) AutomationProperties.SetName(this, Title ?? "");
    }
}

[TemplatePart(Name = "PART_Choices", Type = typeof(Segments))]
public partial class ThemeSwitch
{
    Segments? _choices;

    partial void Made() => Loaded += (_, _) =>
    {
        if (ReadLocalValue(ChoiceProperty) != DependencyProperty.UnsetValue) Apply();
        else if (VaporsoftTheme.OfApp is { } theme) Kit.Write(this, ChoiceProperty, theme.Choice);
    };

    partial void Changed(DependencyPropertyChangedEventArgs e)
    {
        if (e.Property == ChoiceProperty) Apply();
        if (e.Property == ShowTextProperty) ShowTexts();
    }

    void Apply()
    {
        if (_choices != null) _choices.SelectedIndex = (int)Choice;
        if (VaporsoftTheme.OfApp is { } theme && theme.Choice != Choice) theme.Choice = Choice;
    }

    void ShowTexts()
    {
        if (_choices != null) foreach (var s in _choices.Items.OfType<Segment>()) s.ShowsTitle = ShowText;
    }

    /// <inheritdoc/>
#if WINUI
    protected
#else
    public
#endif
    override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        if (_choices != null) _choices.SelectionChanged -= Chosen;
        _choices = GetTemplateChild("PART_Choices") as Segments;
        if (_choices == null) return;
        _choices.SelectedIndex = (int)Choice;
        _choices.SelectionChanged += Chosen;
        ShowTexts();
    }

    void Chosen(object sender, SelectionChangedEventArgs e)
    {
        if (_choices is { SelectedIndex: >= 0 }) Kit.Write(this, ChoiceProperty, (ThemeChoice)_choices.SelectedIndex);
    }
}

[TemplatePart(Name = "PART_ReadAll", Type = typeof(ButtonBase))]
public partial class NotificationList
{
    /// <summary>Defines the <see cref="Unread"/> property.</summary>
    public static readonly DependencyProperty UnreadProperty = DependencyProperty.Register(nameof(Unread), typeof(int), typeof(NotificationList), new PropertyMetadata(0));
    /// <summary>How many messages are unread.</summary>
    public int Unread => (int)GetValue(UnreadProperty);

    /// <summary>Defines the <see cref="IsInner"/> property.</summary>
    public static readonly DependencyProperty IsInnerProperty = Kit.State<NotificationList>(nameof(IsInner));
    /// <summary>Whether it stands in a section, which has the box.</summary>
    public bool IsInner => (bool)GetValue(IsInnerProperty);

    /// <summary>Defines the <see cref="IsEmpty"/> property.</summary>
    public static readonly DependencyProperty IsEmptyProperty = Kit.State<NotificationList>(nameof(IsEmpty), true);
    /// <summary>Whether there are no messages.</summary>
    public bool IsEmpty => (bool)GetValue(IsEmptyProperty);

    partial void Made() => Loaded += (_, _) =>
    {
        SetValue(IsInnerProperty, Kit.IsInner(this));
        Count();
    };

    /// <summary>Marks every message as read, and writes it back to the items.</summary>
    public void MarkAllRead()
    {
        foreach (var n in Kit.Containers<Notification>(this)) Kit.Write(n, Notification.IsReadProperty, true);
    }

    internal void Count() => SetValue(UnreadProperty, Kit.Containers<Notification>(this).Count(n => !n.IsRead));

    /// <inheritdoc/>
#if WINUI
    protected override void OnItemsChanged(object e)
    {
        base.OnItemsChanged(e);
        DispatcherQueue.TryEnqueue(Microsoft.UI.Dispatching.DispatcherQueuePriority.Low, Count);
#else
    protected override void OnItemsChanged(NotifyCollectionChangedEventArgs e)
    {
        base.OnItemsChanged(e);
        Dispatcher.BeginInvoke(Count, System.Windows.Threading.DispatcherPriority.Loaded);
#endif
        SetValue(IsEmptyProperty, Items.Count == 0);
    }

    /// <inheritdoc/>
#if WINUI
    protected
#else
    public
#endif
    override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        if (GetTemplateChild("PART_ReadAll") is ButtonBase all) all.Click += (_, _) => MarkAllRead();
    }

    /// <inheritdoc/>
    protected override bool IsItemItsOwnContainerOverride(object item) => item is Notification;

    /// <inheritdoc/>
    protected override DependencyObject GetContainerForItemOverride() => new Notification();

    /// <inheritdoc/>
    protected override void PrepareContainerForItemOverride(DependencyObject element, object item)
    {
        base.PrepareContainerForItemOverride(element, item);
        if (ReferenceEquals(element, item) || element is not Notification n) return;
        n.DataContext = item;
        Kit.SetTitle(n, Notification.TitleProperty, TitleBinding, item);
        Kit.Set(n, Notification.MessageProperty, MessageBinding);
        Kit.Set(n, Notification.TimeProperty, TimeBinding);
        Kit.Set(n, Notification.KindProperty, KindBinding);
        Kit.Set(n, Notification.IsReadProperty, IsReadBinding);
    }
}

public partial class Notification
{
    partial void Changed(DependencyPropertyChangedEventArgs e)
    {
        if (e.Property == IsReadProperty) (ItemsControl.ItemsControlFromItemContainer(this) as NotificationList)?.Count();
    }
}
