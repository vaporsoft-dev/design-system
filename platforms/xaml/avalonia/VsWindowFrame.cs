using System;
using System.Windows.Input;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Metadata;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;

namespace Vaporsoft
{
    /// <summary>What a caption key asks the window to do. The same names as the web kit's vs:window event.</summary>
    public enum VsWindowAction { Minimise, Maximise, Restore, Close, Pin, FullScreen, Collapse }

    /// <summary>
    /// The Vaporsoft window frame, closed on all sides: a title bar (mark, title, subtitle and slots for a
    /// brand, menu, tabs, a centre field and tools), square caption keys, the body, an optional footer,
    /// resize edges and a corner grip. The Avalonia side of the web's components/WindowChrome.
    /// <para>The frame draws and reports; it never touches a Window itself. It raises
    /// <see cref="DragRequested"/>, <see cref="ResizeRequested"/> and <see cref="ActionRequested"/> (and runs
    /// <see cref="ActionCommand"/> with the action), and shows the state it is given in
    /// <see cref="IsActive"/>, <see cref="IsMaximised"/>, <see cref="IsFullScreen"/>, <see cref="IsPinned"/>
    /// and <see cref="IsCollapsed"/>. <see cref="VsChrome.Attach"/> wires all of it to a real Window, or set
    /// <see cref="DrivesWindow"/> to let the frame do that for the window it sits in.</para>
    /// <para>Platform styles: Classes="mac", "gnome", "studio" or "tool" (none is Windows).
    /// Styles: avares://Vaporsoft.DesignSystem.Avalonia/Vaporsoft.Chrome.axaml.</para>
    /// </summary>
    [TemplatePart("PART_TitleBar", typeof(Control))]
    [TemplatePart("PART_Edges", typeof(Panel))]
    [TemplatePart("PART_Grip", typeof(Control))]
    [PseudoClasses(":inactive", ":max", ":full", ":pinned", ":collapsed")]
    public class VsWindowFrame : ContentControl
    {
        public static readonly StyledProperty<string?> TitleProperty = AvaloniaProperty.Register<VsWindowFrame, string?>(nameof(Title));
        public static readonly StyledProperty<string?> SubtitleProperty = AvaloniaProperty.Register<VsWindowFrame, string?>(nameof(Subtitle));
        /// <summary>The kanji in the app seal. Empty hides the seal.</summary>
        public static readonly StyledProperty<string?> MarkProperty = AvaloniaProperty.Register<VsWindowFrame, string?>(nameof(Mark), "仮");
        /// <summary>Replaces the seal, title and subtitle (for example a brand button that opens the app menu).</summary>
        public static readonly StyledProperty<object?> BrandProperty = AvaloniaProperty.Register<VsWindowFrame, object?>(nameof(Brand));
        /// <summary>A menu bar after the brand.</summary>
        public static readonly StyledProperty<object?> MenuProperty = AvaloniaProperty.Register<VsWindowFrame, object?>(nameof(Menu));
        /// <summary>Tabs after the menu.</summary>
        public static readonly StyledProperty<object?> TabsProperty = AvaloniaProperty.Register<VsWindowFrame, object?>(nameof(Tabs));
        /// <summary>Centred in the free space, for a search or command field. The space round it stays a drag area.</summary>
        public static readonly StyledProperty<object?> CenterProperty = AvaloniaProperty.Register<VsWindowFrame, object?>(nameof(Center));
        /// <summary>Tool keys just before the caption keys.</summary>
        public static readonly StyledProperty<object?> ToolsProperty = AvaloniaProperty.Register<VsWindowFrame, object?>(nameof(Tools));
        /// <summary>A bar under the body (a status line).</summary>
        public static readonly StyledProperty<object?> FooterProperty = AvaloniaProperty.Register<VsWindowFrame, object?>(nameof(Footer));

        public static readonly StyledProperty<bool> ShowMinimiseProperty = AvaloniaProperty.Register<VsWindowFrame, bool>(nameof(ShowMinimise), true);
        public static readonly StyledProperty<bool> ShowMaximiseProperty = AvaloniaProperty.Register<VsWindowFrame, bool>(nameof(ShowMaximise), true);
        public static readonly StyledProperty<bool> ShowCloseProperty = AvaloniaProperty.Register<VsWindowFrame, bool>(nameof(ShowClose), true);
        public static readonly StyledProperty<bool> ShowPinProperty = AvaloniaProperty.Register<VsWindowFrame, bool>(nameof(ShowPin));
        public static readonly StyledProperty<bool> ShowFullScreenProperty = AvaloniaProperty.Register<VsWindowFrame, bool>(nameof(ShowFullScreen));
        public static readonly StyledProperty<bool> ShowCollapseProperty = AvaloniaProperty.Register<VsWindowFrame, bool>(nameof(ShowCollapse));
        /// <summary>Whether the eight edges and corners resize the window.</summary>
        public static readonly StyledProperty<bool> EdgeResizeProperty = AvaloniaProperty.Register<VsWindowFrame, bool>(nameof(EdgeResize), true);
        /// <summary>Whether the corner grip is drawn.</summary>
        public static readonly StyledProperty<bool> ShowGripProperty = AvaloniaProperty.Register<VsWindowFrame, bool>(nameof(ShowGrip));

        /// <summary>Focused: the carmine rule and full ink. False is the unfocused look.</summary>
        public static readonly StyledProperty<bool> IsActiveProperty = AvaloniaProperty.Register<VsWindowFrame, bool>(nameof(IsActive), true);
        public static readonly StyledProperty<bool> IsMaximisedProperty = AvaloniaProperty.Register<VsWindowFrame, bool>(nameof(IsMaximised));
        public static readonly StyledProperty<bool> IsFullScreenProperty = AvaloniaProperty.Register<VsWindowFrame, bool>(nameof(IsFullScreen));
        public static readonly StyledProperty<bool> IsPinnedProperty = AvaloniaProperty.Register<VsWindowFrame, bool>(nameof(IsPinned));
        /// <summary>Folded to its title bar (tool palettes).</summary>
        public static readonly StyledProperty<bool> IsCollapsedProperty = AvaloniaProperty.Register<VsWindowFrame, bool>(nameof(IsCollapsed));

        /// <summary>Run with the <see cref="VsWindowAction"/> when a caption key is pressed, for view models.</summary>
        public static readonly StyledProperty<ICommand?> ActionCommandProperty = AvaloniaProperty.Register<VsWindowFrame, ICommand?>(nameof(ActionCommand));
        /// <summary>When true, the frame wires itself to the Window it is placed in (decorations off, drag, resize, keys).</summary>
        public static readonly StyledProperty<bool> DrivesWindowProperty = AvaloniaProperty.Register<VsWindowFrame, bool>(nameof(DrivesWindow));

        /// <summary>The title as shown: capitals in the studio and tool styles, as on the web.</summary>
        public static readonly DirectProperty<VsWindowFrame, string?> DisplayTitleProperty =
            AvaloniaProperty.RegisterDirect<VsWindowFrame, string?>(nameof(DisplayTitle), o => o.DisplayTitle);

        public string? Title { get => GetValue(TitleProperty); set => SetValue(TitleProperty, value); }
        public string? Subtitle { get => GetValue(SubtitleProperty); set => SetValue(SubtitleProperty, value); }
        public string? Mark { get => GetValue(MarkProperty); set => SetValue(MarkProperty, value); }
        public object? Brand { get => GetValue(BrandProperty); set => SetValue(BrandProperty, value); }
        public object? Menu { get => GetValue(MenuProperty); set => SetValue(MenuProperty, value); }
        public object? Tabs { get => GetValue(TabsProperty); set => SetValue(TabsProperty, value); }
        public object? Center { get => GetValue(CenterProperty); set => SetValue(CenterProperty, value); }
        public object? Tools { get => GetValue(ToolsProperty); set => SetValue(ToolsProperty, value); }
        public object? Footer { get => GetValue(FooterProperty); set => SetValue(FooterProperty, value); }
        public bool ShowMinimise { get => GetValue(ShowMinimiseProperty); set => SetValue(ShowMinimiseProperty, value); }
        public bool ShowMaximise { get => GetValue(ShowMaximiseProperty); set => SetValue(ShowMaximiseProperty, value); }
        public bool ShowClose { get => GetValue(ShowCloseProperty); set => SetValue(ShowCloseProperty, value); }
        public bool ShowPin { get => GetValue(ShowPinProperty); set => SetValue(ShowPinProperty, value); }
        public bool ShowFullScreen { get => GetValue(ShowFullScreenProperty); set => SetValue(ShowFullScreenProperty, value); }
        public bool ShowCollapse { get => GetValue(ShowCollapseProperty); set => SetValue(ShowCollapseProperty, value); }
        public bool EdgeResize { get => GetValue(EdgeResizeProperty); set => SetValue(EdgeResizeProperty, value); }
        public bool ShowGrip { get => GetValue(ShowGripProperty); set => SetValue(ShowGripProperty, value); }
        public bool IsActive { get => GetValue(IsActiveProperty); set => SetValue(IsActiveProperty, value); }
        public bool IsMaximised { get => GetValue(IsMaximisedProperty); set => SetValue(IsMaximisedProperty, value); }
        public bool IsFullScreen { get => GetValue(IsFullScreenProperty); set => SetValue(IsFullScreenProperty, value); }
        public bool IsPinned { get => GetValue(IsPinnedProperty); set => SetValue(IsPinnedProperty, value); }
        public bool IsCollapsed { get => GetValue(IsCollapsedProperty); set => SetValue(IsCollapsedProperty, value); }
        public ICommand? ActionCommand { get => GetValue(ActionCommandProperty); set => SetValue(ActionCommandProperty, value); }
        public bool DrivesWindow { get => GetValue(DrivesWindowProperty); set => SetValue(DrivesWindowProperty, value); }

        private string? _displayTitle;
        public string? DisplayTitle { get => _displayTitle; private set => SetAndRaise(DisplayTitleProperty, ref _displayTitle, value); }

        /// <summary>A press on the title bar's free space: start moving the window.</summary>
        public event Action<PointerPressedEventArgs>? DragRequested;
        /// <summary>A press on an edge, a corner or the grip: start resizing from that edge.</summary>
        public event Action<WindowEdge, PointerPressedEventArgs>? ResizeRequested;
        /// <summary>A caption key, or a double-click on the title bar (Maximise or Restore).</summary>
        public event Action<VsWindowAction>? ActionRequested;

        private Control? _bar;
        private Button? _max, _full, _pin, _fold;
        private IDisposable? _wired;

        public VsWindowFrame()
        {
            Classes.CollectionChanged += (_, _) => UpdateTitle();
            UpdateStates();
        }

        /// <summary>Raises <see cref="ActionRequested"/> and runs <see cref="ActionCommand"/>, as a caption key does.</summary>
        public void Request(VsWindowAction action)
        {
            ActionRequested?.Invoke(action);
            if (ActionCommand is { } c && c.CanExecute(action)) c.Execute(action);
        }

        protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
        {
            base.OnApplyTemplate(e);
            if (_bar != null) _bar.PointerPressed -= OnBarPressed;
            _bar = e.NameScope.Find<Control>("PART_TitleBar");
            if (_bar != null) _bar.PointerPressed += OnBarPressed;

            Key(e, "PART_Minimise", () => VsWindowAction.Minimise);
            _max = Key(e, "PART_Maximise", () => IsMaximised ? VsWindowAction.Restore : VsWindowAction.Maximise);
            _full = Key(e, "PART_FullScreen", () => VsWindowAction.FullScreen);
            _pin = Key(e, "PART_Pin", () => VsWindowAction.Pin);
            _fold = Key(e, "PART_Collapse", () => VsWindowAction.Collapse);
            Key(e, "PART_Close", () => VsWindowAction.Close);
            Key(e, "PART_CloseLead", () => VsWindowAction.Close);

            if (e.NameScope.Find<Panel>("PART_Edges") is { } edges)
                foreach (var c in edges.Children)
                    if (c.Tag is string s && Enum.TryParse<WindowEdge>(s, out var edge)) c.PointerPressed += (_, p) => OnEdgePressed(edge, p);
            if (e.NameScope.Find<Control>("PART_Grip") is { } grip) grip.PointerPressed += (_, p) => OnEdgePressed(WindowEdge.SouthEast, p);
            UpdateStates();
        }

        private Button? Key(TemplateAppliedEventArgs e, string name, Func<VsWindowAction> action)
        {
            var b = e.NameScope.Find<Button>(name);
            if (b != null) b.Click += (_, a) => { a.Handled = true; Request(action()); };
            return b;
        }

        private void OnEdgePressed(WindowEdge edge, PointerPressedEventArgs e)
        {
            if (!EdgeResize || IsMaximised || IsFullScreen || !e.GetCurrentPoint(this).Properties.IsLeftButtonPressed) return;
            e.Handled = true;
            ResizeRequested?.Invoke(edge, e);
        }

        private void OnBarPressed(object? sender, PointerPressedEventArgs e)
        {
            if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed) return;
            // Keys, fields, menus and tabs in the bar handle their own presses.
            for (var v = e.Source as Visual; v != null && v != _bar; v = v.GetVisualParent())
                if (v is Button or TextBox or MenuItem or TabItem or ComboBox or ToggleButton or ListBoxItem) return;
            if (e.ClickCount == 2)
            {
                if (ShowMaximise && !IsFullScreen) Request(IsMaximised ? VsWindowAction.Restore : VsWindowAction.Maximise);
            }
            else if (!IsFullScreen) DragRequested?.Invoke(e);
            e.Handled = true;
        }

        protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
        {
            base.OnPropertyChanged(change);
            var p = change.Property;
            if (p == TitleProperty) UpdateTitle();
            else if (p == IsActiveProperty || p == IsMaximisedProperty || p == IsFullScreenProperty || p == IsPinnedProperty || p == IsCollapsedProperty) UpdateStates();
            else if (p == DrivesWindowProperty) Wire();
        }

        protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
        {
            base.OnAttachedToVisualTree(e);
            Wire();
        }

        protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
        {
            base.OnDetachedFromVisualTree(e);
            _wired?.Dispose();
            _wired = null;
        }

        private void Wire()
        {
            _wired?.Dispose();
            _wired = null;
            if (DrivesWindow && TopLevel.GetTopLevel(this) is Window w) _wired = VsChrome.Attach(w, this);
        }

        private void UpdateTitle()
        {
            var up = Classes.Contains("studio") || Classes.Contains("tool");
            DisplayTitle = up ? Title?.ToUpperInvariant() : Title;
        }

        private void UpdateStates()
        {
            PseudoClasses.Set(":inactive", !IsActive);
            PseudoClasses.Set(":max", IsMaximised);
            PseudoClasses.Set(":full", IsFullScreen);
            PseudoClasses.Set(":pinned", IsPinned);
            PseudoClasses.Set(":collapsed", IsCollapsed);
            if (_max != null) AutomationProperties.SetName(_max, IsMaximised ? "Restore" : "Maximise");
            if (_full != null) AutomationProperties.SetName(_full, IsFullScreen ? "Exit full screen" : "Full screen");
            if (_fold != null) AutomationProperties.SetName(_fold, IsCollapsed ? "Expand" : "Collapse");
            if (_pin != null) AutomationProperties.SetName(_pin, IsPinned ? "Stop keeping on top" : "Keep on top");
        }
    }
}
