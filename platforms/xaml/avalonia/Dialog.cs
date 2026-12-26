using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Automation.Provider;
using Avalonia.Controls;
using Avalonia.Controls.Metadata;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Avalonia.Markup.Xaml.MarkupExtensions;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;

namespace Vaporsoft;

[TemplatePart("PART_Close", typeof(Button))]
[PseudoClasses(":bare")]
public partial class Dialog
{
    static readonly ConditionalWeakTable<TopLevel, List<DialogLayer>> Shown = [];
    // The layer it is on, and the last one, which may still be leaving.
    DialogLayer? _layer, _left;

    static Dialog()
    {
        FocusableProperty.OverrideDefaultValue<Dialog>(true);
        IsTabStopProperty.OverrideDefaultValue<Dialog>(false);
        KeyboardNavigation.TabNavigationProperty.OverrideDefaultValue<Dialog>(KeyboardNavigationMode.Cycle);
        AutomationProperties.ControlTypeOverrideProperty.OverrideDefaultValue<Dialog>(AutomationControlType.Window);
        TitleProperty.Changed.AddClassHandler<Dialog>((d, _) => AutomationProperties.SetName(d, d.Title));
    }

    /// <summary>Makes a dialog. ShowAsync shows it.</summary>
    public Dialog()
    {
        Actions.CollectionChanged += (_, _) => Foot();
        Foot();
        // A Cancel button closes by itself. After its command has run, which still needs the dialog.
        AddHandler(Button.ClickEvent, (_, e) => { if (e.Source is Button { IsCancel: true } or Button { Name: "PART_Close" }) Dispatcher.UIThread.Post(Dismiss); });
    }

    /// <inheritdoc/>
    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == NoteProperty) Foot();
    }

    /// <inheritdoc/>
    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);
        if (Place != DialogPlace.Side) return;
        SetCurrentValue(CornerRadiusProperty, default);
        if (e.NameScope.Find<Border>("Foot") is { } foot) foot.CornerRadius = default;
    }

    // Without buttons and a note there is no foot.
    void Foot() => PseudoClasses.Set(":bare", Actions.Count == 0 && Note == null);

    /// <summary>The person closes the dialog: with Esc, the close button, a Cancel button or a click outside. Set Cancel to keep it open, such as while it saves.</summary>
    public event EventHandler<CancelEventArgs>? Dismissing;

    /// <summary>Where it stands in the window.</summary>
    internal DialogPlace Place { get; set { field = value; DialogMoves.Put(this, value); } }

    /// <summary>Whether the dialog is on the screen.</summary>
    public bool IsOpen => _layer != null;

    /// <summary>Shows a dialog over the window and waits for its answer.</summary>
    /// <typeparam name="T">What the dialog closes with.</typeparam>
    /// <param name="near">The window it belongs to, or any control in it.</param>
    /// <param name="dialog">The dialog. It can be shown again once it is closed.</param>
    /// <returns>What <see cref="Close"/> was given, or the default when the person leaves without an answer.</returns>
    public static async Task<T?> ShowAsync<T>(Visual near, Dialog dialog)
    {
        ArgumentNullException.ThrowIfNull(dialog);
        if (dialog.IsOpen) throw new InvalidOperationException("This dialog is already open.");
        if (TopLevel.GetTopLevel(near) is not { } window || OverlayLayer.GetOverlayLayer(window) is not { } over) throw new InvalidOperationException("A Dialog needs a window that is open.");
        dialog._left?.Finish();
        var stack = Shown.GetValue(window, _ => []);
        var layer = dialog._layer = new DialogLayer(window, dialog, stack);
        over.Children.Add(layer);
        layer.Enter();
        return await layer.Answer is T answer ? answer : default;
    }

    /// <summary>Asks for a yes. The focus starts on the safe answer.</summary>
    /// <param name="near">The window it belongs to, or any control in it.</param>
    /// <param name="title">The decision, such as Delete 3 exports?</param>
    /// <param name="text">What happens.</param>
    /// <param name="confirm">The button that does it, named after what it does, such as Delete 3 files.</param>
    /// <param name="danger">It can't be undone.</param>
    /// <param name="cancel">The button that does not.</param>
    /// <returns>True when the person confirms.</returns>
    public static Task<bool> ConfirmAsync(Visual near, string title, string text, string confirm, bool danger = false, string cancel = "Cancel")
    {
        var yes = new Button { Content = confirm, Classes = { danger ? "danger" : "primary" } };
        var dialog = new Dialog { Title = title, Content = text, IsDanger = danger, Actions = { new Button { Content = cancel, IsCancel = true }, yes } };
        yes.Click += (_, _) => dialog.Close(true);
        return ShowAsync<bool>(near, dialog);
    }

    /// <summary>Closes the dialog and answers whoever shows it. Dialogs on top of it stay.</summary>
    /// <param name="result">The answer.</param>
    public void Close(object? result = null)
    {
        if (_layer is not { } layer) return;
        (_layer, _left) = (null, layer);
        layer.Leave(result);
    }

    /// <summary>Whether a dialog lies over this control, so that it should not take the keys.</summary>
    internal static bool Covers(Visual v) => TopLevel.GetTopLevel(v) is { } window && Shown.TryGetValue(window, out var stack) && stack.Count > 0 && !stack[^1].IsVisualAncestorOf(v);

    // The person leaves: as if they pressed Cancel, when there is one.
    internal void Leave()
    {
        if (this.GetVisualDescendants().OfType<Button>().FirstOrDefault(b => b.IsCancel) is { } cancel) Press(cancel);
        else Dismiss();
    }

    void Dismiss()
    {
        if (!IsOpen) return;
        var e = new CancelEventArgs();
        Dismissing?.Invoke(this, e);
        if (!e.Cancel) Close();
    }

    internal static void Press(Button b)
    {
        if (b.IsEffectivelyEnabled && b.IsEffectivelyVisible) ((IInvokeProvider)ControlAutomationPeer.CreatePeerForElement(b)).Invoke();
    }

    // A form starts in its first field, a question on its safest answer.
    internal InputElement First()
    {
        var all = this.GetVisualDescendants().OfType<InputElement>().Where(c => c.Focusable && c.IsEffectivelyEnabled && c.IsEffectivelyVisible).ToList();
        var actions = all.Where(c => Actions.Any(a => a == c || a.IsVisualAncestorOf(c))).ToList();
        return all.Find(c => c is TextBox && !actions.Contains(c)) ?? all.Find(c => c is Button { IsCancel: true }) ?? actions.FirstOrDefault()
            ?? all.Find(c => c.Name != "PART_Close" && c.IsTabStop) ?? all.FirstOrDefault(c => c.IsTabStop) ?? this;
    }
}

/// <summary>The dimmed page with one dialog on it. Each dialog that is open has its own, and only the top one dims.</summary>
sealed class DialogLayer : Panel
{
    readonly TopLevel _window;
    readonly Dialog _dialog;
    readonly List<DialogLayer> _stack;
    readonly VsWindowFrame? _frame;
    readonly InputElement? _before;
    readonly TaskCompletionSource<object?> _answer = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public DialogLayer(TopLevel window, Dialog dialog, List<DialogLayer> stack)
    {
        (_window, _dialog, _stack) = (window, dialog, stack);
        // The title bar stays free, so that the window can still be moved and closed.
        _frame = window.GetVisualDescendants().OfType<VsWindowFrame>().FirstOrDefault(f => f.DrivesWindow);
        _before = window.FocusManager?.GetFocusedElement() as InputElement;
        Children.Add(dialog);
        stack.Add(this);
        Order();
        AddHandler(KeyDownEvent, Pressed);
        AddHandler(KeyDownEvent, (_, e) => { if (_gone) e.Handled = true; }, RoutingStrategies.Tunnel);
    }

    public Task<object?> Answer => _answer.Task;

    bool IsTop => _stack.Count > 0 && _stack[^1] == this;

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        _window.PropertyChanged += Resized;
        _window.AddHandler(GotFocusEvent, Kept, handledEventsToo: true);
        _window.AddHandler(LostFocusEvent, Kept, handledEventsToo: true);
        Fill();
        Dispatcher.UIThread.Post(() => { if (IsTop && !Holds(Focused)) Take(_dialog.First()); }, DispatcherPriority.Loaded);
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);
        _window.PropertyChanged -= Resized;
        _window.RemoveHandler(GotFocusEvent, Kept);
        _window.RemoveHandler(LostFocusEvent, Kept);
        // The window closed with the dialog still open.
        if (!_gone) _dialog.Close();
    }

    bool _gone;

    public void Enter() => DialogMoves.Enter(this, _dialog, alone: _stack.Count == 1);

    /// <summary>The page has the focus and the answer at once. What is left on the screen can't be used any more.</summary>
    public void Leave(object? result)
    {
        if (_gone) return;
        _gone = true;
        var top = IsTop;
        _stack.Remove(this);
        IsHitTestVisible = false;
        if (_stack.Count > 0) Background = null;
        Order();
        if (top)
        {
            if (_before is { IsEffectivelyEnabled: true, IsEffectivelyVisible: true } && TopLevel.GetTopLevel(_before) == _window) Take(_before);
            else if (_stack.Count > 0) Take(_stack[^1]._dialog.First());
        }
        _answer.TrySetResult(result);
        DialogMoves.Leave(this, _dialog, Remove);
    }

    /// <summary>Ends the way out, so that the dialog can be shown again.</summary>
    public void Finish() => Moves.Finish(_dialog);

    void Remove()
    {
        Children.Clear();
        (Parent as Panel)?.Children.Remove(this);
    }

    // One layer dims, below the top dialog. The others only keep the pointer off what they cover.
    void Order()
    {
        foreach (var layer in _stack)
            if (layer.IsTop) layer[!BackgroundProperty] = new DynamicResourceExtension("Vs.Brush.Scrim");
            else layer.Background = Brushes.Transparent;
        _frame?.Hold(_stack.Count > 0);
    }

    void Resized(object? sender, AvaloniaPropertyChangedEventArgs e) { if (e.Property == TopLevel.ClientSizeProperty) Fill(); }

    void Fill()
    {
        var top = _frame?.BarHeight ?? 0;
        Canvas.SetTop(this, top);
        (Width, Height) = (_window.ClientSize.Width, Math.Max(0, _window.ClientSize.Height - top));
    }

    // Room around the dialog, for its shadow and a click beside it. One at the edge has its place in the window.
    Thickness Room => _dialog.Place == DialogPlace.Side ? new(48, 0, 0, 0) : _dialog.Place == DialogPlace.Top ? new(24, 64, 24, 24) : new(24);

    protected override Size MeasureOverride(Size availableSize)
    {
        foreach (var child in Children) child.Measure(availableSize.Deflate(Room));
        return availableSize;
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        foreach (var child in Children) child.Arrange(new Rect(finalSize).Deflate(Room));
        return finalSize;
    }

    IInputElement? Focused => _window.FocusManager?.GetFocusedElement();

    // The logical tree also leads from a popup back to the control that opened it.
    bool Holds(IInputElement? element) => element is ILogical l && (l == _dialog || _dialog.IsLogicalAncestorOf(l) || (l is Visual v && _dialog.IsVisualAncestorOf(v)));

    void Take(InputElement to) => to.Focus(_before?.Classes.Contains(":focus-visible") == true ? NavigationMethod.Tab : NavigationMethod.Unspecified);

    // Whatever moves the focus out of the top dialog, it comes back.
    void Kept(object? sender, RoutedEventArgs e) => Dispatcher.UIThread.Post(() =>
    {
        if (IsTop && _window is not Window { IsActive: false } && !Holds(Focused)) _dialog.Focus();
    }, DispatcherPriority.Input);

    void Pressed(object? sender, KeyEventArgs e)
    {
        if (e.Handled || e.Key is not (Key.Escape or Key.Enter)) return;
        // Handled in any case: the window would press a button of the page below.
        e.Handled = true;
        if (e.Key == Key.Escape) _dialog.Leave();
        else if (_dialog.GetVisualDescendants().OfType<Button>().FirstOrDefault(b => b.IsDefault) is { } ok) Dialog.Press(ok);
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        if (e.Source != this) return;
        e.Handled = true;
        if (_dialog.ClosesOutside) _dialog.Leave();
    }
}
