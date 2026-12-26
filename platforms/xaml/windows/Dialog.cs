using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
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
using Root = Microsoft.UI.Xaml.XamlRoot;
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
using System.Windows.Documents;
using Root = System.Windows.Window;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
#endif

namespace Vaporsoft;

[TemplatePart(Name = "PART_Close", Type = typeof(ButtonBase))]
public partial class Dialog
{
    static readonly ConditionalWeakTable<Root, List<DialogLayer>> Shown = [];
    // The layer it is on, and the last one, which may still be leaving.
    DialogLayer? _layer, _left;
    ButtonBase? _close;

    /// <summary>Defines the <see cref="HasFoot"/> property.</summary>
    public static readonly DependencyProperty HasFootProperty = Kit.State<Dialog>(nameof(HasFoot));
    /// <summary>Whether it has buttons or a note, which stand below its content.</summary>
    public bool HasFoot => (bool)GetValue(HasFootProperty);
    /// <summary>Defines the <see cref="ShownIcon"/> property.</summary>
    public static readonly DependencyProperty ShownIconProperty = DependencyProperty.Register(nameof(ShownIcon), typeof(string), typeof(Dialog), new PropertyMetadata(null));
    /// <summary>The icon that shows: the one that is set, or the warning of a dangerous step.</summary>
    public string? ShownIcon => (string?)GetValue(ShownIconProperty);

    /// <summary>The person closes the dialog: with Esc, the close button, a Cancel button or a click outside. Set Cancel to keep it open, such as while it saves.</summary>
    public event EventHandler<CancelEventArgs>? Dismissing;

    /// <summary>Where it stands in the window.</summary>
    internal DialogPlace Place { get; set { field = value; DialogMoves.Put(this, value); } }

    /// <summary>Whether the dialog is on the screen.</summary>
    public bool IsOpen => _layer != null;

    partial void Made()
    {
        IsTabStop = false;
        Actions.CollectionChanged += (_, e) =>
        {
            Foot();
#if WINUI
            foreach (var old in e.OldItems?.OfType<ButtonBase>() ?? []) old.Click -= Clicked;
            foreach (var button in e.NewItems?.OfType<ButtonBase>() ?? []) button.Click += Clicked;
#endif
        };
#if !WINUI
        AddHandler(ButtonBase.ClickEvent, new RoutedEventHandler(Clicked));
        KeyboardNavigation.SetTabNavigation(this, KeyboardNavigationMode.Cycle);
        KeyboardNavigation.SetControlTabNavigation(this, KeyboardNavigationMode.Cycle);
#else
        TabFocusNavigation = KeyboardNavigationMode.Cycle;
#endif
    }

#if WINUI
    /// <summary>Defines the IsCancel property.</summary>
    public static readonly DependencyProperty IsCancelProperty = DependencyProperty.RegisterAttached("IsCancel", typeof(bool), typeof(Dialog), new PropertyMetadata(false));
    /// <summary>Defines the IsDefault property.</summary>
    public static readonly DependencyProperty IsDefaultProperty = DependencyProperty.RegisterAttached("IsDefault", typeof(bool), typeof(Dialog), new PropertyMetadata(false));
    /// <summary>Whether a button in Actions leaves the dialog, also for Esc.</summary>
    public static bool GetIsCancel(ButtonBase button) => (bool)button.GetValue(IsCancelProperty);
    /// <summary>Sets whether a button in Actions leaves the dialog, also for Esc.</summary>
    public static void SetIsCancel(ButtonBase button, bool value) => button.SetValue(IsCancelProperty, value);
    /// <summary>Whether Enter presses a button.</summary>
    public static bool GetIsDefault(ButtonBase button) => (bool)button.GetValue(IsDefaultProperty);
    /// <summary>Sets whether Enter presses a button.</summary>
    public static void SetIsDefault(ButtonBase button, bool value) => button.SetValue(IsDefaultProperty, value);

    static bool Leaves(ButtonBase button) => GetIsCancel(button);
    internal static bool Answers(ButtonBase button) => GetIsDefault(button);
    static Root? RootOf(DependencyObject near) => (near as UIElement)?.XamlRoot;
#else
    static bool Leaves(ButtonBase button) => button is Button { IsCancel: true };
    internal static bool Answers(ButtonBase button) => button is Button { IsDefault: true };
    static Root? RootOf(DependencyObject near) => Window.GetWindow(near);
#endif

    // A Cancel button closes by itself. After its command has run, which still needs the dialog.
    void Clicked(object sender, RoutedEventArgs e)
    {
        if ((e.OriginalSource as ButtonBase ?? sender as ButtonBase) is { } button && (button == _close || Leaves(button))) Tree.Later(this, Dismiss);
    }

    partial void Changed(DependencyPropertyChangedEventArgs e)
    {
        if (e.Property == NoteProperty) Foot();
        else if (e.Property == IconProperty || e.Property == IsDangerProperty) SetValue(ShownIconProperty, !string.IsNullOrEmpty(Icon) ? Icon : IsDanger ? "warning" : null);
        else if (e.Property == TitleProperty) AutomationProperties.SetName(this, Title ?? "");
    }

    void Foot() => SetValue(HasFootProperty, Actions.Count > 0 || Note != null);

    /// <inheritdoc/>
#if WINUI
    protected
#else
    public
#endif
    override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        _close = GetTemplateChild("PART_Close") as ButtonBase;
        if (Place == DialogPlace.Side) foreach (var part in new[] { "Shade", "Face", "Foot" }) if (GetTemplateChild(part) is Border box) box.CornerRadius = new(0);
#if WINUI
        if (_close != null) _close.Click += Clicked;
#endif
    }

    /// <summary>Shows a dialog over the window and waits for its answer.</summary>
    /// <typeparam name="T">What the dialog closes with.</typeparam>
    /// <param name="near">The window it belongs to, or any control in it.</param>
    /// <param name="dialog">The dialog. It can be shown again once it is closed.</param>
    /// <returns>What <see cref="Close"/> was given, or the default when the person leaves without an answer.</returns>
    public static async Task<T?> ShowAsync<T>(DependencyObject near, Dialog dialog)
    {
        ArgumentNullException.ThrowIfNull(near);
        ArgumentNullException.ThrowIfNull(dialog);
        if (dialog.IsOpen) throw new InvalidOperationException("This dialog is already open.");
        if (RootOf(near) is not { } window) throw new InvalidOperationException("A Dialog needs a window that is open.");
        dialog._left?.Finish();
        var layer = dialog._layer = new DialogLayer(window, near, dialog, Shown.GetValue(window, _ => []));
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
    public static Task<bool> ConfirmAsync(DependencyObject near, string title, string text, string confirm, bool danger = false, string cancel = "Cancel")
    {
        var (yes, no) = (new Button { Content = confirm }, new Button { Content = cancel });
        VaporsoftTheme.Dress(yes, danger ? "Vs.Button.Danger" : "Vs.Button.Primary");
#if WINUI
        SetIsCancel(no, true);
#else
        no.IsCancel = true;
#endif
        var dialog = new Dialog { Title = title, Content = text, IsDanger = danger, Actions = { no, yes } };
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
    internal static bool Covers(FrameworkElement control) => RootOf(control) is { } window && Shown.TryGetValue(window, out var stack) && stack.Count > 0 && Tree.Above<DialogLayer>(control) != stack[^1];

    IEnumerable<ButtonBase> Buttons => Tree.Below<ButtonBase>(this).Where(Reaches);

    // The person leaves: as if they pressed Cancel, when there is one.
    internal void Leave()
    {
        if (Buttons.FirstOrDefault(Leaves) is { } cancel) Press(cancel);
        else Dismiss();
    }

    internal void Accept() { if (Buttons.FirstOrDefault(Answers) is { } ok) Press(ok); }

    void Dismiss()
    {
        if (!IsOpen) return;
        var e = new CancelEventArgs();
        Dismissing?.Invoke(this, e);
        if (!e.Cancel) Close();
    }

    static void Press(ButtonBase button)
    {
        var peer = FrameworkElementAutomationPeer.CreatePeerForElement(button);
        (peer?.GetPattern(PatternInterface.Invoke) as IInvokeProvider)?.Invoke();
    }

#if WINUI
    static bool Reaches(Control c) => c.IsTabStop && c.IsEnabled && c.Visibility == Visibility.Visible && c.ActualWidth > 0;
#else
    static bool Reaches(Control c) => c.Focusable && c.IsEnabled && c.IsVisible;
#endif

    // A form starts in its first field, a question on its safest answer.
    internal Control First()
    {
        var all = Tree.Below<Control>(this).Where(c => Reaches(c) && c.IsTabStop).ToList();
        var actions = all.Where(c => Actions.OfType<DependencyObject>().Any(a => Tree.IsIn(c, a))).ToList();
        return all.Find(c => c is TextBox && !actions.Contains(c)) ?? all.Find(c => c is ButtonBase b && Leaves(b)) ?? actions.FirstOrDefault() ?? all.Find(c => c != _close) ?? all.FirstOrDefault() ?? this;
    }

    /// <inheritdoc/>
    protected override AutomationPeer OnCreateAutomationPeer() => new Peer(this);

    // A screen reader says that a window has opened, and its title.
    sealed partial class Peer(Dialog dialog) : FrameworkElementAutomationPeer(dialog)
    {
        protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Window;
        protected override string GetClassNameCore() => nameof(Dialog);
        protected override bool IsDialogCore() => true;
    }
}

/// <summary>The dimmed page with one dialog on it. Each dialog that is open has its own, and only the top one dims.</summary>
sealed partial class DialogLayer : Grid
{
    readonly Root _window;
    readonly Dialog _dialog;
    readonly List<DialogLayer> _stack;
    readonly object? _before;
    readonly TaskCompletionSource<object?> _answer = new(TaskCreationOptions.RunContinuationsAsynchronously);
    bool _left;

    public DialogLayer(Root window, DependencyObject near, Dialog dialog, List<DialogLayer> stack)
    {
        (_window, _dialog, _stack) = (window, dialog, stack);
        // Room around the dialog, for its shadow and a click beside it.
        dialog.Margin = dialog.Place switch { DialogPlace.Side => new(48, 0, 0, 0), DialogPlace.Top => new(24, 64, 24, 24), _ => new(24) };
        if (dialog.Place == DialogPlace.Middle) (dialog.HorizontalAlignment, dialog.VerticalAlignment) = (HorizontalAlignment.Center, VerticalAlignment.Center);
        Children.Add(dialog);
        _before = Focused;
        stack.Add(this);
        Loaded += (_, _) => { if (IsTop && !Holds(Focused)) Take(_dialog.First()); };
        // The window closed with the dialog still open. This also comes, a little later, for a layer that is done, when the dialog may be open again.
        Unloaded += (_, _) => { if (!_left) _dialog.Close(); };
        KeyDown += Pressed;
        PreviewKeyDown += (_, e) => { if (_left) e.Handled = true; };
        Open(near);
        Order();
        DialogMoves.Enter(this, dialog, alone: stack.Count == 1);
    }

    public Task<object?> Answer => _answer.Task;

    bool IsTop => _stack.Count > 0 && _stack[^1] == this;

    /// <summary>The page has the focus and the answer at once. What is left on the screen can't be used any more.</summary>
    public void Leave(object? result)
    {
        if (_left) return;
        _left = true;
        var top = IsTop;
        _stack.Remove(this);
        Free();
        IsHitTestVisible = false;
        if (_stack.Count > 0) Dim(false);
        Order();
        if (top)
        {
            if (_before is Control { IsEnabled: true, IsLoaded: true } before) Take(before);
            else if (_stack.Count > 0) Take(_stack[^1]._dialog.First());
        }
        _answer.TrySetResult(result);
        DialogMoves.Leave(this, _dialog, () => { Shut(); Children.Clear(); });
    }

    /// <summary>Ends the way out, so that the dialog can be shown again.</summary>
    public void Finish() => Moves.Finish(_dialog);

    void Order()
    {
        foreach (var layer in _stack) layer.Dim(layer.IsTop);
        Bar?.Hold(_stack.Count > 0);
    }

    void Pressed(object sender, KeyEventArgs e)
    {
        if (e.Handled || e.Key is not (Key.Escape or Key.Enter)) return;
        // Handled in any case: the window would press a button of the page below.
        e.Handled = true;
        if (e.Key == Key.Escape) _dialog.Leave();
        else _dialog.Accept();
    }

    void Beside() { if (_dialog.ClosesOutside) _dialog.Leave(); }

    bool Holds(object? element) => Tree.Above<DialogLayer>(element) == this;

#if WINUI
    readonly Popup _popup = new() { ShouldConstrainToRootBounds = true };

    VsTitleBar? Bar => Tree.Below<VsTitleBar>(_window.Content).FirstOrDefault();

    object? Focused => FocusManager.GetFocusedElement(_window);

    static void Take(Control to) => to.Focus(FocusState.Programmatic);

    void Open(DependencyObject near)
    {
        RequestedTheme = (near as FrameworkElement)?.ActualTheme ?? ElementTheme.Default;
        PointerPressed += (_, e) => { if (!ReferenceEquals(e.OriginalSource, this)) return; e.Handled = true; Beside(); };
        _popup.XamlRoot = _window;
        _popup.Child = this;
        _window.Changed += Resized;
        FocusManager.GettingFocus += Keep;
        Fill();
        _popup.IsOpen = true;
    }

    void Free() => FocusManager.GettingFocus -= Keep;

    void Shut()
    {
        _window.Changed -= Resized;
        _popup.IsOpen = false;
        _popup.Child = null;
    }

    void Resized(XamlRoot sender, XamlRootChangedEventArgs args) => Fill();

    // The title bar stays free, so that the window can still be moved and closed.
    void Fill()
    {
        var top = Bar is { } bar ? bar.Stage?.BarBottom ?? bar.ActualHeight : 0;
        _popup.VerticalOffset = top;
        (Width, Height) = (_window.Size.Width, Math.Max(0, _window.Size.Height - top));
    }

    void Dim(bool on) => Background = on ? VaporsoftTheme.BrushOf("Scrim", ActualTheme) : new SolidColorBrush(Microsoft.UI.Colors.Transparent);

    // The focus can't go to the page below or to a dialog under this one. A menu or a list that is open stands beside both.
    void Keep(object? sender, GettingFocusEventArgs e)
    {
        if (!IsTop || e.NewFocusedElement is not UIElement to || to.XamlRoot != _window || Holds(to)) return;
        if (Tree.Above<DialogLayer>(to) == null && !Tree.IsIn(to, _window.Content)) return;
        if (!e.TrySetNewFocusedElement(_dialog.First())) e.TryCancel();
    }
#else
    Over? _over;

    VsTitleBar? Bar => Tree.Below<VsTitleBar>(_window).FirstOrDefault();

    static object? Focused => Keyboard.FocusedElement;

    static void Take(Control to) => to.Focus();

    void Open(DependencyObject near)
    {
        if (_window.Content is not UIElement page || AdornerLayer.GetAdornerLayer(page) is not { } over) throw new InvalidOperationException("A Dialog needs a window with a page in it.");
        MouseDown += (_, e) => { if (e.OriginalSource != this) return; e.Handled = true; Beside(); };
        _window.PreviewGotKeyboardFocus += Keep;
        over.Add(_over = new(page, this));
    }

    void Free() => _window.PreviewGotKeyboardFocus -= Keep;

    void Shut()
    {
        if (_over == null) return;
        (VisualTreeHelper.GetParent(_over) as AdornerLayer)?.Remove(_over);
        _over.Free();
        _over = null;
    }

    void Dim(bool on)
    {
        if (on) SetResourceReference(BackgroundProperty, "Vs.Brush.Scrim");
        else Background = Brushes.Transparent;
    }

    // The focus can't go to the page below or to a dialog under this one. A menu or a list that is open has a window of its own.
    void Keep(object sender, KeyboardFocusChangedEventArgs e)
    {
        if (!IsTop || Holds(e.NewFocus) || e.NewFocus is not Visual to || PresentationSource.FromVisual(to) != PresentationSource.FromVisual(_window)) return;
        e.Handled = true;
        if (!Holds(e.OldFocus)) Tree.Later(this, () => { if (IsTop && !Holds(Focused)) Take(_dialog.First()); });
    }

    // Lays the dialog over the page of the window.
    sealed class Over : Adorner
    {
        UIElement? _child;

        public Over(UIElement page, UIElement child) : base(page)
        {
            _child = child;
            AddVisualChild(child);
            AddLogicalChild(child);
        }

        public void Free()
        {
            RemoveVisualChild(_child);
            RemoveLogicalChild(_child);
            _child = null;
        }

        // What a page hands down, such as the window it is in, reaches the dialog by this way.
        protected override System.Collections.IEnumerator LogicalChildren => (_child == null ? [] : new[] { _child }).GetEnumerator();
        protected override int VisualChildrenCount => _child == null ? 0 : 1;
        protected override Visual GetVisualChild(int index) => _child!;
        protected override Size MeasureOverride(Size constraint)
        {
            _child?.Measure(AdornedElement.RenderSize);
            return AdornedElement.RenderSize;
        }
        protected override Size ArrangeOverride(Size finalSize)
        {
            _child?.Arrange(new(finalSize));
            return finalSize;
        }
    }
#endif
}
