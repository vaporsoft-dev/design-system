using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Metadata;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.VisualTree;

namespace Vaporsoft;

/// <summary>Children of one width in as many columns as fit, each line as high as its highest one. It can show a page of them. Used by templates.</summary>
public sealed class CardPanel : Panel, INavigableContainer
{
    /// <summary>Defines the <see cref="MinCardWidth"/> property.</summary>
    public static readonly StyledProperty<double> MinCardWidthProperty = AvaloniaProperty.Register<CardPanel, double>(nameof(MinCardWidth), 160);
    /// <summary>Defines the <see cref="Spacing"/> property.</summary>
    public static readonly StyledProperty<double> SpacingProperty = AvaloniaProperty.Register<CardPanel, double>(nameof(Spacing), 12);
    /// <summary>Defines the <see cref="LineSpacing"/> property.</summary>
    public static readonly StyledProperty<double> LineSpacingProperty = AvaloniaProperty.Register<CardPanel, double>(nameof(LineSpacing), 12);
    /// <summary>Defines the <see cref="Lines"/> property.</summary>
    public static readonly StyledProperty<int> LinesProperty = AvaloniaProperty.Register<CardPanel, int>(nameof(Lines));
    /// <summary>Defines the <see cref="Page"/> property.</summary>
    public static readonly StyledProperty<int> PageProperty = AvaloniaProperty.Register<CardPanel, int>(nameof(Page));

    static CardPanel() => AffectsMeasure<CardPanel>(MinCardWidthProperty, SpacingProperty, LineSpacingProperty, LinesProperty, PageProperty);

    /// <summary>The least width of a child.</summary>
    public double MinCardWidth { get => GetValue(MinCardWidthProperty); set => SetValue(MinCardWidthProperty, value); }
    /// <summary>The space between two columns.</summary>
    public double Spacing { get => GetValue(SpacingProperty); set => SetValue(SpacingProperty, value); }
    /// <summary>The space between two lines.</summary>
    public double LineSpacing { get => GetValue(LineSpacingProperty); set => SetValue(LineSpacingProperty, value); }
    /// <summary>How many lines a page has. 0 shows all on one page.</summary>
    public int Lines { get => GetValue(LinesProperty); set => SetValue(LinesProperty, value); }
    /// <summary>The page that shows, from 0.</summary>
    public int Page { get => GetValue(PageProperty); set => SetValue(PageProperty, value); }

    /// <summary>How many pages there are at this width.</summary>
    public int Pages { get; private set; } = 1;

    internal event Action? PagesChanged;

    Tiles _fit = new(1, 1, 0);

    // The children on this page, line by line.
    IEnumerable<Control[]> Shown => Children.Where(c => c.IsVisible).Skip(Lines > 0 ? Math.Clamp(Page, 0, Pages - 1) * Lines * _fit.Columns : 0).Take(Lines > 0 ? Lines * _fit.Columns : int.MaxValue).Chunk(_fit.Columns);

    /// <inheritdoc/>
    protected override Size MeasureOverride(Size availableSize)
    {
        var count = Children.Count(c => c.IsVisible);
        _fit = Tiles.Fit(availableSize.Width, MinCardWidth, Spacing, stretch: true);
        // Fewer children than columns share the width.
        if (count > 0 && count < _fit.Columns) _fit = double.IsInfinity(availableSize.Width) ? _fit with { Columns = count } : new(count, (availableSize.Width - (count - 1) * Spacing) / count, 0);
        var pages = Lines > 0 ? Math.Max(1, (count + Lines * _fit.Columns - 1) / (Lines * _fit.Columns)) : 1;
        if (pages != Pages) { Pages = pages; PagesChanged?.Invoke(); }
        var width = Math.Min(availableSize.Width, _fit.Columns * (_fit.Width + Spacing) - Spacing);
        var scale = UseLayoutRounding ? LayoutHelper.GetLayoutScale(this) : 0;
        double height = 0;
        foreach (var line in Shown)
        {
            for (var i = 0; i < line.Length; i++)
                line[i].Measure(new(CardColumnLayout.At(i, _fit.Columns, Spacing, width, scale).Width, double.PositiveInfinity));
            height += line.Max(c => c.DesiredSize.Height) + LineSpacing;
        }
        // The last page keeps the height of a full one, so that nothing below it moves.
        if (pages > 1 && Shown.Count() is var lines && lines < Lines) height += (Lines - lines) * (Children[0].DesiredSize.Height + LineSpacing);
        return new(width, Math.Max(0, height - LineSpacing));
    }

    /// <inheritdoc/>
    protected override Size ArrangeOverride(Size finalSize)
    {
        double y = 0;
        // Arrange can receive a different width than Measure. Keep that pass's column
        // count (and page boundaries), but lay out the edges in the actual space.
        var scale = UseLayoutRounding ? LayoutHelper.GetLayoutScale(this) : 0;
        var seen = new HashSet<Control>(ReferenceEqualityComparer.Instance);
        foreach (var line in Shown)
        {
            var height = line.Max(c => c.DesiredSize.Height);
            for (var i = 0; i < line.Length; i++)
            {
                var (left, width) = CardColumnLayout.At(i, _fit.Columns, Spacing, finalSize.Width, scale);
                line[i].Arrange(new(left, y, width, height));
                seen.Add(line[i]);
            }
            y += height + LineSpacing;
        }
        foreach (var child in Children) if (!seen.Contains(child)) child.Arrange(default);
        return finalSize;
    }

    /// <inheritdoc/>
    IInputElement? INavigableContainer.GetControl(NavigationDirection direction, IInputElement? from, bool wrap)
    {
        var (at, last) = (from is Control c ? Children.IndexOf(c) : -1, Children.Count - 1);
        var to = direction switch
        {
            NavigationDirection.First => 0,
            NavigationDirection.Last => last,
            NavigationDirection.Left or NavigationDirection.Previous => at - 1,
            NavigationDirection.Right or NavigationDirection.Next => at + 1,
            // On one line all four arrows go from one to the next.
            NavigationDirection.Up => at - (_fit.Columns > last ? 1 : _fit.Columns),
            NavigationDirection.Down => at + (_fit.Columns > last ? 1 : _fit.Columns),
            _ => at,
        };
        return to >= 0 && to <= last ? Children[to] : null;
    }
}

public partial class ChoiceCards
{
    /// <summary>Makes the cards. One of them is always chosen.</summary>
    public ChoiceCards() => SelectionMode = SelectionMode.AlwaysSelected;

    /// <inheritdoc/>
    protected override bool NeedsContainerOverride(object? item, int index, out object? recycleKey) => NeedsContainer<ChoiceCard>(item, out recycleKey);

    /// <inheritdoc/>
    protected override Control CreateContainerForItemOverride(object? item, int index, object? recycleKey) => new ChoiceCard();

    /// <inheritdoc/>
    protected override void PrepareContainerForItemOverride(Control container, object? item, int index)
    {
        base.PrepareContainerForItemOverride(container, item, index);
        if (container == item || container is not ChoiceCard card) return;
        Kit.SetTitle(card, ChoiceCard.TitleProperty, TitleBinding, item);
        Kit.Set(card, ChoiceCard.TextProperty, TextBinding);
        Kit.Set(card, ChoiceCard.IconProperty, IconBinding);
    }
}

public partial class ChoiceCard
{
    static ChoiceCard()
    {
        TitleProperty.Changed.AddClassHandler<ChoiceCard>((c, _) => c.Say());
        TextProperty.Changed.AddClassHandler<ChoiceCard>((c, _) => c.Say());
    }

    void Say() => AutomationProperties.SetName(this, string.IsNullOrEmpty(Text) ? Title : $"{Title}, {Text}");
}

[TemplatePart("PART_ItemsPresenter", typeof(ItemsPresenter))]
[TemplatePart("PART_Back", typeof(Button))]
[TemplatePart("PART_Next", typeof(Button))]
[TemplatePart("PART_Page", typeof(TextBlock))]
[PseudoClasses(":pages", ":footer")]
public partial class PackageCard
{
    CardPanel? _panel;
    Button? _back, _next;
    TextBlock? _text;

    static PackageCard()
    {
        FocusableProperty.OverrideDefaultValue<PackageCard>(false);
        FooterProperty.Changed.AddClassHandler<PackageCard>((c, _) => c.PseudoClasses.Set(":footer", c.Footer != null));
    }

    /// <summary>The page of parts that shows, from 0.</summary>
    public int Page { get => _panel?.Page ?? 0; set { if (_panel != null) { _panel.Page = Math.Clamp(value, 0, _panel.Pages - 1); ShowPage(); } } }

    /// <summary>How many pages of parts there are at this width.</summary>
    public int Pages => _panel?.Pages ?? 1;

    /// <inheritdoc/>
    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);
        _back = e.NameScope.Find<Button>("PART_Back");
        _next = e.NameScope.Find<Button>("PART_Next");
        _text = e.NameScope.Find<TextBlock>("PART_Page");
        if (_back != null) _back.Click += (_, _) => Page--;
        if (_next != null) _next.Click += (_, _) => Page++;
        ShowPage();
    }

    // The panel is there once its presenter is, and it tells when a new width or list changes the pages.
    internal void Follow(CardPanel panel)
    {
        _panel = panel;
        // In the middle of a layout, so the buttons come right after it.
        panel.PagesChanged += () => Avalonia.Threading.Dispatcher.UIThread.Post(() => { Page = Page; ShowPage(); });
        ShowPage();
    }

    /// <inheritdoc/>
    protected override Size ArrangeOverride(Size finalSize)
    {
        if (_panel == null && ItemsPanelRoot is CardPanel panel) Follow(panel);
        return base.ArrangeOverride(finalSize);
    }

    void ShowPage()
    {
        PseudoClasses.Set(":pages", Pages > 1);
        if (_text != null) _text.Text = string.Create(CultureInfo.CurrentCulture, $"{Page + 1} / {Pages}");
        if (_back != null) _back.IsEnabled = Page > 0;
        if (_next != null) _next.IsEnabled = Page < Pages - 1;
    }

    /// <inheritdoc/>
    protected override bool NeedsContainerOverride(object? item, int index, out object? recycleKey) => NeedsContainer<PackagePart>(item, out recycleKey);

    /// <inheritdoc/>
    protected override Control CreateContainerForItemOverride(object? item, int index, object? recycleKey) => new PackagePart();

    /// <inheritdoc/>
    protected override void PrepareContainerForItemOverride(Control container, object? item, int index)
    {
        base.PrepareContainerForItemOverride(container, item, index);
        if (container == item || container is not PackagePart part) return;
        Kit.SetTitle(part, PackagePart.TitleProperty, TitleBinding, item);
        Kit.Set(part, PackagePart.DetailProperty, DetailBinding);
        Kit.Set(part, PackagePart.IconProperty, IconBinding);
    }
}

public partial class PackagePart
{
    /// <summary>Defines the <see cref="ShownIcon"/> property.</summary>
    public static readonly DirectProperty<PackagePart, string?> ShownIconProperty = AvaloniaProperty.RegisterDirect<PackagePart, string?>(nameof(ShownIcon), p => p.ShownIcon);

    /// <summary>The icon that shows: the one that is set, or the one of a folder or a type of file.</summary>
    public string? ShownIcon { get; private set => SetAndRaise(ShownIconProperty, ref field, value); }

    static PackagePart()
    {
        FocusableProperty.OverrideDefaultValue<PackagePart>(false);
        foreach (var p in new AvaloniaProperty[] { TitleProperty, DetailProperty, IconProperty }) p.Changed.AddClassHandler<PackagePart>((c, _) => c.Update());
    }

    void Update()
    {
        ShownIcon = !string.IsNullOrEmpty(Icon) ? Icon : Title is not { Length: > 0 } name ? null : name.EndsWith('/') ? "folder" : name.IndexOf('.') is > -1 and var dot && dot < name.Length - 1 ? FileText.Icon(name) : null;
        AutomationProperties.SetName(this, string.IsNullOrEmpty(Detail) ? Title : $"{Title}, {Detail}");
    }
}
