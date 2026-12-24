using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Globalization;
using System.Linq;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Controls.Metadata;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;

namespace Vaporsoft;

[TemplatePart("PART_Rows", typeof(ItemsControl))]
[TemplatePart("PART_Count", typeof(TextBlock))]
[PseudoClasses(":same")]
public partial class CompareView
{
    ItemsControl? _list;
    TextBlock? _count;
    INotifyCollectionChanged? _before, _after;

    /// <summary>All rows, also those that are the same.</summary>
    public IReadOnlyList<Compared> Rows { get; private set; } = [];

    static CompareView()
    {
        FocusableProperty.OverrideDefaultValue<CompareView>(false);
        BeforeProperty.Changed.AddClassHandler<CompareView>((c, e) => c.Follow(ref c._before, e.NewValue));
        AfterProperty.Changed.AddClassHandler<CompareView>((c, e) => c.Follow(ref c._after, e.NewValue));
        OnlyChangesProperty.Changed.AddClassHandler<CompareView>((c, _) => c.Show());
    }

    void Follow(ref INotifyCollectionChanged? was, object? now)
    {
        if (was != null) was.CollectionChanged -= ListChanged;
        was = now as INotifyCollectionChanged;
        if (was != null) was.CollectionChanged += ListChanged;
        Compare();
    }

    void ListChanged(object? sender, NotifyCollectionChangedEventArgs e) => Compare();

    void Compare()
    {
        Rows = Compared.Of(Read(Before), Read(After));
        Show();
    }

    // Names with values: a dictionary, pairs, tuples, or Detail elements.
    static IEnumerable<(string, string)> Read(IEnumerable? list)
    {
        static string Text(object? value) => Convert.ToString(value, CultureInfo.CurrentCulture) ?? "";
        if (list is IDictionary map) { foreach (DictionaryEntry e in map) yield return (Text(e.Key), Text(e.Value)); yield break; }
        foreach (var item in list ?? Array.Empty<object>())
            yield return item switch
            {
                KeyValuePair<string, string> p => (p.Key, p.Value ?? ""),
                KeyValuePair<string, object?> p => (p.Key, Text(p.Value)),
                System.Runtime.CompilerServices.ITuple { Length: 2 } t => (Text(t[0]), Text(t[1])),
                Detail d => (d.Title ?? "", Text(d.Value)),
                _ => (Text(item), ""),
            };
    }

    /// <inheritdoc/>
    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);
        _list = e.NameScope.Find<ItemsControl>("PART_Rows");
        _count = e.NameScope.Find<TextBlock>("PART_Count");
        Show();
    }

    void Show()
    {
        if (_list == null) return;
        _list.ItemsSource = OnlyChanges ? Rows.Where(r => r.Change != Change.Same).ToArray() : Rows;
        int Count(Change change) => Rows.Count(r => r.Change == change);
        var parts = new[] { (Count(Change.Changed), "changed"), (Count(Change.Added), "added"), (Count(Change.Removed), "removed") }.Where(p => p.Item1 > 0).Select(p => $"{p.Item1:N0} {p.Item2}").ToArray();
        if (_count != null) _count.Text = parts.Length == 0 ? "No differences" : string.Join(", ", parts);
        PseudoClasses.Set(":same", parts.Length == 0 && OnlyChanges);
    }
}

/// <summary>Names and values written in XAML, for a <see cref="CompareView"/>.</summary>
public sealed class DetailSet : List<Detail>;

/// <summary>What someone wants to give.</summary>
/// <param name="amount">The amount.</param>
/// <param name="message">What they wrote, or null.</param>
public sealed class TipEventArgs(decimal amount, string? message) : EventArgs
{
    /// <summary>The amount.</summary>
    public decimal Amount => amount;
    /// <summary>What they wrote, or null.</summary>
    public string? Message => message;
}

[TemplatePart("PART_Amounts", typeof(ListBox))]
[TemplatePart("PART_Own", typeof(TextBox))]
[TemplatePart("PART_Send", typeof(Button))]
[PseudoClasses(":wrong", ":note")]
public partial class TipPanel
{
    ListBox? _amounts;
    TextBox? _own;
    Button? _send;
    List<decimal> _set = [];
    bool _busy;

    /// <summary>Defines the <see cref="Limits"/> property.</summary>
    public static readonly DirectProperty<TipPanel, string?> LimitsProperty = AvaloniaProperty.RegisterDirect<TipPanel, string?>(nameof(Limits), t => t.Limits);
    /// <summary>What a wrong amount is told.</summary>
    public string? Limits { get; private set => SetAndRaise(LimitsProperty, ref field, value); }

    /// <summary>The button was pressed with an amount that can be paid. The payment is up to you.</summary>
    public event EventHandler<TipEventArgs>? Sent;

    static TipPanel()
    {
        FocusableProperty.OverrideDefaultValue<TipPanel>(false);
        foreach (var p in new AvaloniaProperty[] { AmountsProperty, FormatProperty, MinProperty, MaxProperty }) p.Changed.AddClassHandler<TipPanel>((t, _) => t.Fill());
        foreach (var p in new AvaloniaProperty[] { AmountProperty, IsSendingProperty, NoteProperty }) p.Changed.AddClassHandler<TipPanel>((t, _) => t.Update());
    }

    /// <summary>Whether the amount can be paid.</summary>
    public bool CanSend => !IsSending && !Wrong && Money.Fits(Amount, Min, Max);

    // Something is in the field, and it is no amount.
    bool Wrong => _own is { Text.Length: > 0 } own && !string.IsNullOrWhiteSpace(own.Text) && Money.Read(own.Text, Min, Max) == null;

    /// <inheritdoc/>
    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);
        _amounts = e.NameScope.Find<ListBox>("PART_Amounts");
        _own = e.NameScope.Find<TextBox>("PART_Own");
        _send = e.NameScope.Find<Button>("PART_Send");
        if (_amounts != null) _amounts.SelectionChanged += (_, _) =>
        {
            if (_busy || _amounts.SelectedIndex < 0) return;
            _busy = true;
            if (_own != null) _own.Text = "";
            _busy = false;
            SetCurrentValue(AmountProperty, _set[_amounts.SelectedIndex]);
            Update();
        };
        if (_own != null) _own.PropertyChanged += (_, a) =>
        {
            if (_busy || a.Property != TextBox.TextProperty) return;
            // While it is no amount the panel has none, so that nothing wrong can go out.
            SetCurrentValue(AmountProperty, Money.Read(_own.Text, Min, Max) ?? 0);
            Update();
        };
        if (_own != null) _own.KeyDown += (_, a) => { if (a.Key == Key.Enter && CanSend) { a.Handled = true; Send(); } };
        if (_send != null) _send.Click += (_, _) => Send();
        Fill();
    }

    void Send() { if (CanSend) Sent?.Invoke(this, new(Amount, string.IsNullOrWhiteSpace(Message) ? null : Message.Trim())); }

    void Fill()
    {
        if (_amounts == null) return;
        _set = Money.List(Amounts).Where(a => Money.Fits(a, Min, Max)).ToList();
        _busy = true;
        _amounts.ItemsSource = _set.ConvertAll(a => Money.Write(a, Format));
        _amounts.IsVisible = _set.Count > 0;
        _busy = false;
        Limits = $"From {Money.Write(Min, Format)} to {Money.Write(Max, Format)}.";
        Update();
    }

    void Update()
    {
        if (_amounts == null) return;
        _busy = true;
        var own = _own is { Text.Length: > 0 };
        _amounts.SelectedIndex = own ? -1 : _set.IndexOf(Amount);
        // An amount from the app that is none of the buttons goes in the field.
        if (_own is { IsKeyboardFocusWithin: false } && !own && AllowOwn && Amount > 0 && _amounts.SelectedIndex < 0) _own.Text = Amount.ToString("0.##", CultureInfo.CurrentCulture);
        _busy = false;
        PseudoClasses.Set(":wrong", Wrong);
        PseudoClasses.Set(":note", !string.IsNullOrEmpty(Note));
        if (_own != null) AutomationProperties.SetHelpText(_own, Wrong ? Limits : null);
        if (_send == null) return;
        _send.IsEnabled = CanSend;
        _send.Content = IsSending ? "One moment" : Money.Fits(Amount, Min, Max) && !Wrong ? $"Tip {Money.Write(Amount, Format)}" : "Tip";
    }
}

[TemplatePart("PART_Action", typeof(Button))]
[PseudoClasses(":locked")]
public partial class LockedContent
{
    /// <summary>The button that opens it was pressed.</summary>
    public event EventHandler<RoutedEventArgs>? ActionClick;

    static LockedContent()
    {
        FocusableProperty.OverrideDefaultValue<LockedContent>(false);
        IsLockedProperty.Changed.AddClassHandler<LockedContent>((c, _) => c.PseudoClasses.Set(":locked", c.IsLocked));
    }

    /// <summary>Makes it, locked.</summary>
    public LockedContent() => PseudoClasses.Set(":locked", true);

    /// <inheritdoc/>
    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);
        if (e.NameScope.Find<Button>("PART_Action") is { } action) action.Click += (_, a) => ActionClick?.Invoke(this, a);
    }
}

/// <summary>Holds what a <see cref="LockedContent"/> covers: out of reach for Tab, the pointer and a screen reader while it is locked. Used by its template.</summary>
public sealed class LockedBody : Decorator
{
    /// <summary>Defines the <see cref="IsLocked"/> property.</summary>
    public static readonly StyledProperty<bool> IsLockedProperty = LockedContent.IsLockedProperty.AddOwner<LockedBody>();
    /// <summary>Whether it is out of reach.</summary>
    public bool IsLocked { get => GetValue(IsLockedProperty); set => SetValue(IsLockedProperty, value); }

    static LockedBody() => IsLockedProperty.Changed.AddClassHandler<LockedBody>((b, _) => b.Update());

    /// <summary>Makes it, locked.</summary>
    public LockedBody() => Update();

    void Update() => IsEnabled = !IsLocked;

    /// <inheritdoc/>
    protected override AutomationPeer OnCreateAutomationPeer() => new Peer(this);

    sealed class Peer : ControlAutomationPeer
    {
        readonly LockedBody _body;
        public Peer(LockedBody body) : base(body)
        {
            _body = body;
            body.PropertyChanged += (_, e) => { if (e.Property == IsLockedProperty) { InvalidateChildren(); RaiseChildrenChangedEvent(); } };
        }
        protected override IReadOnlyList<AutomationPeer>? GetChildrenCore() => _body.IsLocked ? null : base.GetChildrenCore();
    }
}
