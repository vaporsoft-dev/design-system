using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.Specialized;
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
using Windows.Foundation;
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
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
#endif

namespace Vaporsoft;

[TemplatePart(Name = "PART_Rows", Type = typeof(ItemsControl))]
[TemplatePart(Name = "PART_Count", Type = typeof(TextBlock))]
public partial class CompareView
{
    ItemsControl? _list;
    TextBlock? _count;

    /// <summary>All rows, also those that are the same.</summary>
    public IReadOnlyList<Compared> Rows { get; private set; } = [];

    /// <summary>Defines the <see cref="IsSame"/> property.</summary>
    public static readonly DependencyProperty IsSameProperty = Kit.State<CompareView>(nameof(IsSame));
    /// <summary>Whether only the changes should show and there are none.</summary>
    public bool IsSame => (bool)GetValue(IsSameProperty);

    partial void Made() => IsTabStop = false;

    partial void Changed(DependencyPropertyChangedEventArgs e)
    {
        if (e.Property == BeforeProperty || e.Property == AfterProperty)
        {
            if (e.OldValue is INotifyCollectionChanged was) was.CollectionChanged -= ListChanged;
            if (e.NewValue is INotifyCollectionChanged now) now.CollectionChanged += ListChanged;
            Compare();
        }
        else if (e.Property == OnlyChangesProperty) Show();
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
#if WINUI
    protected
#else
    public
#endif
    override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        _list = GetTemplateChild("PART_Rows") as ItemsControl;
        _count = GetTemplateChild("PART_Count") as TextBlock;
        Show();
    }

    void Show()
    {
        if (_list == null) return;
        _list.ItemsSource = OnlyChanges ? Rows.Where(r => r.Change != Change.Same).ToArray() : Rows;
        int Count(Change change) => Rows.Count(r => r.Change == change);
        var parts = new[] { (Count(Change.Changed), "changed"), (Count(Change.Added), "added"), (Count(Change.Removed), "removed") }.Where(p => p.Item1 > 0).Select(p => $"{p.Item1:N0} {p.Item2}").ToArray();
        if (_count != null) _count.Text = parts.Length == 0 ? "No differences" : string.Join(", ", parts);
        SetValue(IsSameProperty, parts.Length == 0 && OnlyChanges);
    }
}

/// <summary>A line of a <see cref="CompareView"/>. Used by its template.</summary>
public sealed partial class ComparedRow : Control
{
    /// <summary>Defines the <see cref="Row"/> property.</summary>
    public static readonly DependencyProperty RowProperty = DependencyProperty.Register(nameof(Row), typeof(object), typeof(ComparedRow), new PropertyMetadata(null, (d, e) => AutomationProperties.SetName(d, (e.NewValue as Compared)?.Spoken ?? "")));
    /// <summary>What it shows.</summary>
    public Compared? Row { get => (Compared?)GetValue(RowProperty); set => SetValue(RowProperty, value); }

#if WINUI
    /// <summary>Makes a line.</summary>
    public ComparedRow() => (DefaultStyleKey, IsTabStop) = (typeof(ComparedRow), false);
#else
    static ComparedRow()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ComparedRow), new FrameworkPropertyMetadata(typeof(ComparedRow)));
        FocusableProperty.OverrideMetadata(typeof(ComparedRow), new FrameworkPropertyMetadata(false));
    }
#endif
}

/// <summary>Names and values written in XAML, for a <see cref="CompareView"/>.</summary>
public sealed partial class DetailSet : List<Detail>;

/// <summary>What someone wants to give.</summary>
/// <param name="amount">The amount.</param>
/// <param name="message">What they wrote, or null.</param>
public sealed partial class TipEventArgs(decimal amount, string? message) : EventArgs
{
    /// <summary>The amount.</summary>
    public decimal Amount => amount;
    /// <summary>What they wrote, or null.</summary>
    public string? Message => message;
}

[TemplatePart(Name = "PART_Amounts", Type = typeof(Selector))]
[TemplatePart(Name = "PART_Own", Type = typeof(TextBox))]
[TemplatePart(Name = "PART_Send", Type = typeof(ButtonBase))]
public partial class TipPanel
{
    Selector? _amounts;
    TextBox? _own;
    ButtonBase? _send;
    List<decimal> _set = [];
    bool _busy;

    /// <summary>Defines the <see cref="Limits"/> property.</summary>
    public static readonly DependencyProperty LimitsProperty = DependencyProperty.Register(nameof(Limits), typeof(string), typeof(TipPanel), new PropertyMetadata(null));
    /// <summary>What a wrong amount is told.</summary>
    public string? Limits => (string?)GetValue(LimitsProperty);

    /// <summary>Defines the <see cref="IsWrong"/> property.</summary>
    public static readonly DependencyProperty IsWrongProperty = Kit.State<TipPanel>(nameof(IsWrong));
    /// <summary>Whether something is in the field that is no amount.</summary>
    public bool IsWrong => (bool)GetValue(IsWrongProperty);

    /// <summary>The button was pressed with an amount that can be paid. The payment is up to you.</summary>
    public event EventHandler<TipEventArgs>? Sent;

#if WINUI
    // The XAML of WinUI 3 can't write a decimal, so its properties are doubles.
    static decimal Exact(double value) => value is > -1e15 and < 1e15 ? Math.Round((decimal)value, 2) : 0;
    void Take(decimal amount) => Kit.Write(this, AmountProperty, (double)amount);
#else
    static decimal Exact(decimal value) => value;
    void Take(decimal amount) => Kit.Write(this, AmountProperty, amount);
#endif

    decimal Now => Exact(Amount);
    decimal Least => Exact(Min);
    decimal Most => Exact(Max);

    /// <summary>Whether the amount can be paid.</summary>
    public bool CanSend => !IsSending && !Wrong && Money.Fits(Now, Least, Most);

    bool Wrong => !string.IsNullOrWhiteSpace(_own?.Text) && Money.Read(_own.Text, Least, Most) == null;

    partial void Made() => IsTabStop = false;

    partial void Changed(DependencyPropertyChangedEventArgs e)
    {
        var p = e.Property;
        if (p == AmountsProperty || p == FormatProperty || p == MinProperty || p == MaxProperty) Fill();
        else if (p == AmountProperty || p == IsSendingProperty) Update();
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
        _amounts = GetTemplateChild("PART_Amounts") as Selector;
        _own = GetTemplateChild("PART_Own") as TextBox;
        _send = GetTemplateChild("PART_Send") as ButtonBase;
        if (_amounts != null) _amounts.SelectionChanged += (_, _) =>
        {
            if (_busy || _amounts.SelectedIndex < 0) return;
            if (_own != null) Write("");
            Take(_set[_amounts.SelectedIndex]);
            Update();
        };
        if (_own != null)
        {
            _own.TextChanged += (_, _) =>
            {
                if (_own.Text == _written) return;
                _written = null;
                // While it is no amount the panel has none, so that nothing wrong can go out.
                Take(Money.Read(_own.Text, Least, Most) ?? 0);
                Update();
            };
            _own.KeyDown += (_, a) => { if (a.Key == Key.Enter && CanSend) { a.Handled = true; Send(); } };
        }
        if (_send != null) _send.Click += (_, _) => Send();
        Fill();
    }

    // What the panel wrote in the field itself. WinUI 3 tells of a new text only later, when it is no use to say that the panel is busy.
    string? _written;
    void Write(string text) { _written = text; _own!.Text = text; }

    void Send() { if (CanSend) Sent?.Invoke(this, new(Now, string.IsNullOrWhiteSpace(Message) ? null : Message.Trim())); }

    void Fill()
    {
        if (_amounts == null) return;
        _set = Money.List(Amounts).Where(a => Money.Fits(a, Least, Most)).ToList();
        _busy = true;
        _amounts.ItemsSource = _set.ConvertAll(a => Money.Write(a, Format));
        _amounts.Visibility = _set.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
        _busy = false;
        SetValue(LimitsProperty, $"From {Money.Write(Least, Format)} to {Money.Write(Most, Format)}.");
        Update();
    }

    void Update()
    {
        if (_amounts == null) return;
        _busy = true;
        var own = _own is { Text.Length: > 0 };
        _amounts.SelectedIndex = own ? -1 : _set.IndexOf(Now);
        // An amount from the app that is none of the buttons goes in the field.
        if (_own != null && !Types(_own) && !own && AllowOwn && Now > 0 && _amounts.SelectedIndex < 0) Write(Now.ToString("0.##", CultureInfo.CurrentCulture));
        _busy = false;
        SetValue(IsWrongProperty, Wrong);
        if (_own != null) AutomationProperties.SetHelpText(_own, Wrong ? Limits ?? "" : "");
        if (_send == null) return;
        _send.IsEnabled = CanSend;
        _send.Content = IsSending ? "One moment" : Money.Fits(Now, Least, Most) && !Wrong ? $"Tip {Money.Write(Now, Format)}" : "Tip";
    }

#if WINUI
    static bool Types(TextBox field) => field.FocusState != FocusState.Unfocused;
#else
    static bool Types(TextBox field) => field.IsKeyboardFocusWithin;
#endif
}

[TemplatePart(Name = "PART_Action", Type = typeof(ButtonBase))]
public partial class LockedContent
{
    /// <summary>The button that opens it was pressed.</summary>
    public event RoutedEventHandler? ActionClick;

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
#if WINUI
        Tree.Clip(GetTemplateChild("Room") as FrameworkElement);
#endif
        if (GetTemplateChild("PART_Action") is ButtonBase action) action.Click += (_, e) => ActionClick?.Invoke(this, e);
    }
}

/// <summary>Holds what a <see cref="LockedContent"/> covers: out of reach for Tab, the pointer and a screen reader while it is locked. Used by its template.</summary>
#if WINUI
public sealed partial class LockedBody : ContentControl
#else
public sealed class LockedBody : Decorator
#endif
{
    /// <summary>Defines the <see cref="IsLocked"/> property.</summary>
    public static readonly DependencyProperty IsLockedProperty = DependencyProperty.Register(nameof(IsLocked), typeof(bool), typeof(LockedBody), new PropertyMetadata(true, (d, _) => ((LockedBody)d).Update()));
    /// <summary>Whether it is out of reach.</summary>
    public bool IsLocked { get => (bool)GetValue(IsLockedProperty); set => SetValue(IsLockedProperty, value); }

    /// <summary>Makes it, locked.</summary>
    public LockedBody()
    {
#if WINUI
        IsTabStop = false;
        HorizontalContentAlignment = HorizontalAlignment.Stretch;
        VerticalContentAlignment = VerticalAlignment.Stretch;
#endif
        Update();
    }

    void Update()
    {
        IsEnabled = !IsLocked;
        IsHitTestVisible = !IsLocked;
#if WINUI
        FrameworkElementAutomationPeer.FromElement(this)?.RaiseAutomationEvent(AutomationEvents.StructureChanged);
#else
        UIElementAutomationPeer.FromElement(this)?.ResetChildrenCache();
#endif
    }

    /// <inheritdoc/>
    protected override AutomationPeer OnCreateAutomationPeer() => new Peer(this);

    sealed partial class Peer(LockedBody body) : FrameworkElementAutomationPeer(body)
    {
        protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Group;
#if WINUI
        protected override IList<AutomationPeer> GetChildrenCore() => body.IsLocked ? [] : base.GetChildrenCore();
#else
        protected override List<AutomationPeer>? GetChildrenCore() => body.IsLocked ? null : base.GetChildrenCore();
#endif
    }
}
