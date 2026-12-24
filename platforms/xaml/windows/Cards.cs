using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
#if WINUI
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Automation.Provider;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Data;
using Windows.Foundation;
using BindingBase = Microsoft.UI.Xaml.Data.Binding;
using Key = Windows.System.VirtualKey;
using KeyEventArgs = Microsoft.UI.Xaml.Input.KeyRoutedEventArgs;
using Vector = Windows.Foundation.Point;
#else
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
#endif

namespace Vaporsoft;

/// <summary>Children of one width in as many columns as fit, each line as high as its highest one. It can show a page of them. Used by templates.</summary>
public sealed partial class CardPanel : Panel
{
    static DependencyProperty Of<T>(string name, T value) => DependencyProperty.Register(name, typeof(T), typeof(CardPanel), new PropertyMetadata(value, (d, _) => ((CardPanel)d).InvalidateMeasure()));

    /// <summary>Defines the <see cref="MinCardWidth"/> property.</summary>
    public static readonly DependencyProperty MinCardWidthProperty = Of(nameof(MinCardWidth), 160.0);
    /// <summary>Defines the <see cref="Spacing"/> property.</summary>
    public static readonly DependencyProperty SpacingProperty = Of(nameof(Spacing), 12.0);
    /// <summary>Defines the <see cref="LineSpacing"/> property.</summary>
    public static readonly DependencyProperty LineSpacingProperty = Of(nameof(LineSpacing), 12.0);
    /// <summary>Defines the <see cref="Lines"/> property.</summary>
    public static readonly DependencyProperty LinesProperty = Of(nameof(Lines), 0);
    /// <summary>Defines the <see cref="Page"/> property.</summary>
    public static readonly DependencyProperty PageProperty = Of(nameof(Page), 0);

    /// <summary>The least width of a child.</summary>
    public double MinCardWidth { get => (double)GetValue(MinCardWidthProperty); set => SetValue(MinCardWidthProperty, value); }
    /// <summary>The space between two columns.</summary>
    public double Spacing { get => (double)GetValue(SpacingProperty); set => SetValue(SpacingProperty, value); }
    /// <summary>The space between two lines.</summary>
    public double LineSpacing { get => (double)GetValue(LineSpacingProperty); set => SetValue(LineSpacingProperty, value); }
    /// <summary>How many lines a page has. 0 shows all on one page.</summary>
    public int Lines { get => (int)GetValue(LinesProperty); set => SetValue(LinesProperty, value); }
    /// <summary>The page that shows, from 0.</summary>
    public int Page { get => (int)GetValue(PageProperty); set => SetValue(PageProperty, value); }

    /// <summary>How many pages there are at this width.</summary>
    public int Pages { get; private set; } = 1;

    internal Tiles Fit { get; private set; } = new(1, 1, 0);

    // The children on this page, line by line.
    IEnumerable<UIElement[]> Shown => Seen.Skip(Lines > 0 ? Math.Clamp(Page, 0, Pages - 1) * Lines * Fit.Columns : 0).Take(Lines > 0 ? Lines * Fit.Columns : int.MaxValue).Chunk(Fit.Columns);
    IEnumerable<UIElement> Seen => Children.OfType<UIElement>().Where(c => c.Visibility == Visibility.Visible);

    /// <inheritdoc/>
    protected override Size MeasureOverride(Size availableSize)
    {
        var count = Seen.Count();
        Fit = Tiles.Fit(availableSize.Width, MinCardWidth, Spacing, stretch: true);
        // Fewer children than columns share the width.
        if (count > 0 && count < Fit.Columns) Fit = double.IsInfinity(availableSize.Width) ? Fit with { Columns = count } : new(count, (availableSize.Width - (count - 1) * Spacing) / count, 0);
        var pages = Lines > 0 ? Math.Max(1, (count + Lines * Fit.Columns - 1) / (Lines * Fit.Columns)) : 1;
        var changed = pages != Pages;
        Pages = pages;
        if (ItemsControl.GetItemsOwner(this) is PackageCard card) card.Follow(this, changed);
        double height = 0;
        foreach (var line in Shown)
        {
            foreach (var child in line) child.Measure(new(Fit.Width, double.PositiveInfinity));
            height += line.Max(c => c.DesiredSize.Height) + LineSpacing;
        }
        // The last page keeps the height of a full one, so that nothing below it moves.
        if (pages > 1 && Shown.Count() is var lines && lines < Lines) height += (Lines - lines) * (Seen.First().DesiredSize.Height + LineSpacing);
        return new(Math.Max(0, Fit.Columns * (Fit.Width + Spacing) - Spacing), Math.Max(0, height - LineSpacing));
    }

    /// <inheritdoc/>
    protected override Size ArrangeOverride(Size finalSize)
    {
        double y = 0;
        var seen = new HashSet<UIElement>(ReferenceEqualityComparer.Instance);
        foreach (var line in Shown)
        {
            var height = line.Max(c => c.DesiredSize.Height);
            for (var i = 0; i < line.Length; i++) { line[i].Arrange(new(i * (Fit.Width + Spacing), y, Fit.Width, height)); seen.Add(line[i]); }
            y += height + LineSpacing;
        }
        foreach (var child in Children.OfType<UIElement>()) if (!seen.Contains(child)) child.Arrange(new(0, 0, 0, 0));
        return finalSize;
    }
}

public partial class ChoiceCards
{
    int _chosen;

    // One of the cards is always chosen.
    partial void Made()
    {
        SelectionMode = Single;
        SelectionChanged += (_, _) => Choose();
        Loaded += (_, _) => Choose();
    }

#if WINUI
    const ListViewSelectionMode Single = ListViewSelectionMode.Single;

    /// <inheritdoc/>
    protected override void OnItemsChanged(object e)
#else
    const SelectionMode Single = SelectionMode.Single;

    /// <inheritdoc/>
    protected override void OnItemsChanged(System.Collections.Specialized.NotifyCollectionChangedEventArgs e)
#endif
    {
        base.OnItemsChanged(e);
        Tree.Later(this, Choose);
    }

    void Choose()
    {
        if (SelectedIndex >= 0) _chosen = SelectedIndex;
        else if (Items.Count > 0 && IsLoaded) SelectedIndex = Math.Min(_chosen, Items.Count - 1);
    }

    /// <inheritdoc/>
    protected override bool IsItemItsOwnContainerOverride(object item) => item is ChoiceCard;

    /// <inheritdoc/>
    protected override DependencyObject GetContainerForItemOverride() => new ChoiceCard();

    /// <inheritdoc/>
    protected override void PrepareContainerForItemOverride(DependencyObject element, object item)
    {
        base.PrepareContainerForItemOverride(element, item);
        if (ReferenceEquals(element, item) || element is not ChoiceCard card) return;
        Part.Set(card, ChoiceCard.TitleProperty, TitleBinding, item);
        Part.Set(card, ChoiceCard.TextProperty, TextBinding);
        Part.Set(card, ChoiceCard.IconProperty, IconBinding);
    }

    /// <summary>An arrow key chooses the card next to this one.</summary>
    protected override void OnKeyDown(KeyEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        if (!e.Handled && Held.Nothing && Tree.Below<CardPanel>(this).FirstOrDefault() is { Fit: var fit } && Items.Count > 0)
        {
            var (at, last, side) = (SelectedIndex, Items.Count - 1, FlowDirection == FlowDirection.RightToLeft ? -1 : 1);
            // On one line all four arrows go from one to the next.
            var alone = fit.Columns > last;
            int? to = e.Key switch
            {
                Key.Left => at - side,
                Key.Right => at + side,
                Key.Up => alone ? at - 1 : fit.Go(at, 0, -1, last + 1),
                Key.Down => alone ? at + 1 : fit.Go(at, 0, 1, last + 1),
                Key.Home => 0,
                Key.End => last,
                _ => null,
            };
            if (to is { } index)
            {
                SelectedIndex = Math.Clamp(index, 0, last);
#if WINUI
                (ContainerFromIndex(SelectedIndex) as Control)?.Focus(FocusState.Keyboard);
#else
                (ItemContainerGenerator.ContainerFromIndex(SelectedIndex) as UIElement)?.Focus();
#endif
                e.Handled = true;
            }
        }
        base.OnKeyDown(e);
    }
}

public partial class ChoiceCard
{
    partial void Changed(DependencyPropertyChangedEventArgs e) => Part.Say(this, Title, Text);
}

/// <summary>What the parts of a list have in common.</summary>
static class Part
{
    /// <summary>Gives a part the value of its item that a binding names. Without a binding its title is the item itself.</summary>
    public static void Set(FrameworkElement part, DependencyProperty property, BindingBase? binding, object? item = null)
    {
        if (binding != null) part.SetBinding(property, binding);
        else if (item != null) part.SetValue(property, Convert.ToString(item, CultureInfo.CurrentCulture));
    }

    /// <summary>What a screen reader says of it.</summary>
    public static void Say(DependencyObject part, string? title, string? more) => AutomationProperties.SetName(part, string.IsNullOrEmpty(more) ? title ?? "" : $"{title}, {more}");
}

[TemplatePart(Name = "PART_Back", Type = typeof(ButtonBase))]
[TemplatePart(Name = "PART_Next", Type = typeof(ButtonBase))]
[TemplatePart(Name = "PART_Page", Type = typeof(TextBlock))]
public partial class PackageCard
{
    CardPanel? _panel;
    ButtonBase? _back, _next;
    TextBlock? _text;

    /// <summary>Defines the <see cref="HasPages"/> property.</summary>
    public static readonly DependencyProperty HasPagesProperty = Kit.State<PackageCard>(nameof(HasPages));
    /// <summary>Whether the parts need more than one page at this width.</summary>
    public bool HasPages => (bool)GetValue(HasPagesProperty);

    /// <summary>The page of parts that shows, from 0.</summary>
    public int Page { get => _panel?.Page ?? 0; set { if (_panel != null) { _panel.Page = Math.Clamp(value, 0, _panel.Pages - 1); ShowPage(); } } }

    /// <summary>How many pages of parts there are at this width.</summary>
    public int Pages => _panel?.Pages ?? 1;

    partial void Made() => IsTabStop = false;

    /// <inheritdoc/>
#if WINUI
    protected
#else
    public
#endif
    override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        _back = GetTemplateChild("PART_Back") as ButtonBase;
        _next = GetTemplateChild("PART_Next") as ButtonBase;
        _text = GetTemplateChild("PART_Page") as TextBlock;
        if (_back != null) _back.Click += (_, _) => Page--;
        if (_next != null) _next.Click += (_, _) => Page++;
        ShowPage();
    }

    // The panel tells when a new width or list changes the pages. That is in the middle of a layout, so the buttons come right after it.
    internal void Follow(CardPanel panel, bool changed)
    {
        if (panel == _panel && !changed) return;
        _panel = panel;
        Tree.Later(this, () => Page = Page);
    }

    void ShowPage()
    {
        if (Pages > 1 != HasPages) SetValue(HasPagesProperty, Pages > 1);
        if (_text != null) _text.Text = string.Create(CultureInfo.CurrentCulture, $"{Page + 1} / {Pages}");
        if (_back != null) _back.IsEnabled = Page > 0;
        if (_next != null) _next.IsEnabled = Page < Pages - 1;
    }

    /// <inheritdoc/>
    protected override bool IsItemItsOwnContainerOverride(object item) => item is PackagePart;

    /// <inheritdoc/>
    protected override DependencyObject GetContainerForItemOverride() => new PackagePart();

    /// <inheritdoc/>
    protected override void PrepareContainerForItemOverride(DependencyObject element, object item)
    {
        base.PrepareContainerForItemOverride(element, item);
        if (ReferenceEquals(element, item) || element is not PackagePart part) return;
        Part.Set(part, PackagePart.TitleProperty, TitleBinding, item);
        Part.Set(part, PackagePart.DetailProperty, DetailBinding);
        Part.Set(part, PackagePart.IconProperty, IconBinding);
    }
}

public partial class PackagePart
{
    /// <summary>Defines the <see cref="ShownIcon"/> property.</summary>
    public static readonly DependencyProperty ShownIconProperty = DependencyProperty.Register(nameof(ShownIcon), typeof(string), typeof(PackagePart), new PropertyMetadata(null));
    /// <summary>The icon that shows: the one that is set, or the one of a folder or a type of file.</summary>
    public string? ShownIcon => (string?)GetValue(ShownIconProperty);

    partial void Made() => IsTabStop = false;

    partial void Changed(DependencyPropertyChangedEventArgs e)
    {
        SetValue(ShownIconProperty, !string.IsNullOrEmpty(Icon) ? Icon : Title is not { Length: > 0 } name ? null : name.EndsWith('/') ? "folder" : name.IndexOf('.') is > -1 and var dot && dot < name.Length - 1 ? FileText.Icon(name) : null);
        Part.Say(this, Title, Detail);
    }
}
