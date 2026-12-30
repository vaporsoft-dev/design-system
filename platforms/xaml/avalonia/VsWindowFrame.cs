using System;
using System.Windows.Input;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Metadata;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.VisualTree;

namespace Vaporsoft
{
    /// <summary>
    /// The Vaporsoft window frame, closed on all sides: one of the seven windows, with its title bar
    /// (<see cref="VsTitleBar"/>), side panel, page and foot, resize edges and a corner grip. The Avalonia side of the web's
    /// components/WindowChrome.
    /// <para>The frame draws and reports; it never touches a Window itself. It raises
    /// <see cref="DragRequested"/>, <see cref="ResizeRequested"/> and <see cref="ActionRequested"/> (and runs
    /// <see cref="ActionCommand"/> with the action), and shows the state it is given in
    /// <see cref="IsActive"/>, <see cref="IsMaximised"/>, <see cref="IsFullScreen"/>, <see cref="IsPinned"/>
    /// and <see cref="IsCollapsed"/>. <see cref="VsChrome.Attach"/> wires all of it to a real Window, or set
    /// <see cref="DrivesWindow"/> to let the frame do that for the window it sits in.</para>
    /// <para>Its template is in Vaporsoft.Chrome.axaml.</para>
    /// </summary>
    [TemplatePart("PART_TitleBar", typeof(VsTitleBar))]
    [TemplatePart("PART_Stage", typeof(VsWindowStage))]
    [TemplatePart("PART_Edges", typeof(Panel))]
    [TemplatePart("PART_Grip", typeof(Control))]
    [TemplatePart("PART_Border", typeof(Border))]
    [PseudoClasses(":max", ":full", ":collapsed")]
    public class VsWindowFrame : ContentControl
    {
        /// <summary>Defines <see cref="PageCornerRadius"/>.</summary>
        public static readonly StyledProperty<CornerRadius?> PageCornerRadiusProperty = AvaloniaProperty.Register<VsWindowFrame, CornerRadius?>(
            nameof(PageCornerRadius), validate: r => r is not { } c || Valid(c.TopLeft) && Valid(c.TopRight) && Valid(c.BottomRight) && Valid(c.BottomLeft));
        static bool Valid(double value) => double.IsFinite(value) && value >= 0;
        /// <summary>Tray page corners in DIPs (top-left, top-right, bottom-right, bottom-left).
        /// Null retains the active look's own appearance. Does not change the title bar or OS window.</summary>
        public CornerRadius? PageCornerRadius { get => GetValue(PageCornerRadiusProperty); set => SetValue(PageCornerRadiusProperty, value); }

        /// <summary>Defines the Title property.</summary>
        public static readonly StyledProperty<string?> TitleProperty = AvaloniaProperty.Register<VsWindowFrame, string?>(nameof(Title));
        /// <summary>Defines the Subtitle property.</summary>
        public static readonly StyledProperty<string?> SubtitleProperty = AvaloniaProperty.Register<VsWindowFrame, string?>(nameof(Subtitle));
        /// <summary>A sentence under the subtitle, for the heading of Chamber and Section.</summary>
        public static readonly StyledProperty<string?> NoteProperty = AvaloniaProperty.Register<VsWindowFrame, string?>(nameof(Note));
        /// <summary>The kanji of the app, for the heading of Section. Empty shows none.</summary>
        public static readonly StyledProperty<string?> MarkProperty = AvaloniaProperty.Register<VsWindowFrame, string?>(nameof(Mark), "仮");
        /// <summary>Which of the seven windows it is. System is the one of the computer.</summary>
        public static readonly StyledProperty<WindowLook> LookProperty = AvaloniaProperty.Register<VsWindowFrame, WindowLook>(nameof(Look));
        /// <summary>A menu bar after the brand.</summary>
        public static readonly StyledProperty<object?> MenuProperty = AvaloniaProperty.Register<VsWindowFrame, object?>(nameof(Menu));
        /// <summary>Centred in the free space, for a search or command field. The space round it stays a drag area.</summary>
        public static readonly StyledProperty<object?> CenterProperty = AvaloniaProperty.Register<VsWindowFrame, object?>(nameof(Center));
        /// <summary>A bar under the body (a status line).</summary>
        public static readonly StyledProperty<object?> FooterProperty = AvaloniaProperty.Register<VsWindowFrame, object?>(nameof(Footer));

        /// <summary>The app's own side panel, usually a Sidebar.</summary>
        public static readonly StyledProperty<object?> SidebarProperty = AvaloniaProperty.Register<VsWindowFrame, object?>(nameof(Sidebar));
        /// <summary>Which window keys it has.</summary>
        public static readonly StyledProperty<WindowKeys> KeysProperty = AvaloniaProperty.Register<VsWindowFrame, WindowKeys>(nameof(Keys));
        /// <summary>Whether the launcher of Rack shows names.</summary>
        public static readonly StyledProperty<bool> IsLauncherWideProperty = AvaloniaProperty.Register<VsWindowFrame, bool>(nameof(IsLauncherWide));

        /// <summary>Defines the ShowMinimise property.</summary>
        public static readonly StyledProperty<bool> ShowMinimiseProperty = AvaloniaProperty.Register<VsWindowFrame, bool>(nameof(ShowMinimise), true);
        /// <summary>Defines the ShowMaximise property.</summary>
        public static readonly StyledProperty<bool> ShowMaximiseProperty = AvaloniaProperty.Register<VsWindowFrame, bool>(nameof(ShowMaximise), true);
        /// <summary>Defines the ShowClose property.</summary>
        public static readonly StyledProperty<bool> ShowCloseProperty = AvaloniaProperty.Register<VsWindowFrame, bool>(nameof(ShowClose), true);
        /// <summary>Defines the ShowPin property.</summary>
        public static readonly StyledProperty<bool> ShowPinProperty = AvaloniaProperty.Register<VsWindowFrame, bool>(nameof(ShowPin));
        /// <summary>Defines the ShowFullScreen property.</summary>
        public static readonly StyledProperty<bool> ShowFullScreenProperty = AvaloniaProperty.Register<VsWindowFrame, bool>(nameof(ShowFullScreen));
        /// <summary>Defines the ShowCollapse property.</summary>
        public static readonly StyledProperty<bool> ShowCollapseProperty = AvaloniaProperty.Register<VsWindowFrame, bool>(nameof(ShowCollapse));
        /// <summary>Defines the ShowSnap property.</summary>
        public static readonly StyledProperty<bool> ShowSnapProperty = AvaloniaProperty.Register<VsWindowFrame, bool>(nameof(ShowSnap));
        /// <summary>Defines the ShowPanelKey property.</summary>
        public static readonly StyledProperty<bool> ShowPanelKeyProperty = AvaloniaProperty.Register<VsWindowFrame, bool>(nameof(ShowPanelKey));
        /// <summary>The width of the side panel with that Sidebar, or 0 for the one that the window has.</summary>
        public static readonly StyledProperty<double> SidebarWidthProperty = AvaloniaProperty.Register<VsWindowFrame, double>(nameof(SidebarWidth));
        /// <summary>Whether the side panel shows.</summary>
        public static readonly StyledProperty<bool> IsSidebarOpenProperty = AvaloniaProperty.Register<VsWindowFrame, bool>(nameof(IsSidebarOpen), true, defaultBindingMode: Avalonia.Data.BindingMode.TwoWay);
        /// <summary>Whether the eight edges and corners resize the window.</summary>
        public static readonly StyledProperty<bool> EdgeResizeProperty = AvaloniaProperty.Register<VsWindowFrame, bool>(nameof(EdgeResize), true);
        /// <summary>Whether the corner grip is drawn.</summary>
        public static readonly StyledProperty<bool> ShowGripProperty = AvaloniaProperty.Register<VsWindowFrame, bool>(nameof(ShowGrip));

        /// <summary>Focused: the carmine rule and full ink. False is the unfocused look.</summary>
        public static readonly StyledProperty<bool> IsActiveProperty = AvaloniaProperty.Register<VsWindowFrame, bool>(nameof(IsActive), true);
        /// <summary>Defines the IsMaximised property.</summary>
        public static readonly StyledProperty<bool> IsMaximisedProperty = AvaloniaProperty.Register<VsWindowFrame, bool>(nameof(IsMaximised));
        /// <summary>Defines the IsFullScreen property.</summary>
        public static readonly StyledProperty<bool> IsFullScreenProperty = AvaloniaProperty.Register<VsWindowFrame, bool>(nameof(IsFullScreen));
        /// <summary>Defines the IsPinned property.</summary>
        public static readonly StyledProperty<bool> IsPinnedProperty = AvaloniaProperty.Register<VsWindowFrame, bool>(nameof(IsPinned));
        /// <summary>Folded to its title bar (tool palettes).</summary>
        public static readonly StyledProperty<bool> IsCollapsedProperty = AvaloniaProperty.Register<VsWindowFrame, bool>(nameof(IsCollapsed));

        /// <summary>Run with the <see cref="VsWindowAction"/> when a caption key is pressed, for view models.</summary>
        public static readonly StyledProperty<ICommand?> ActionCommandProperty = AvaloniaProperty.Register<VsWindowFrame, ICommand?>(nameof(ActionCommand));
        /// <summary>When true, the frame wires itself to the Window it is placed in (decorations off, drag, resize, keys).</summary>
        public static readonly StyledProperty<bool> DrivesWindowProperty = AvaloniaProperty.Register<VsWindowFrame, bool>(nameof(DrivesWindow));

        /// <summary>The name of the app or the document.</summary>
        public string? Title { get => GetValue(TitleProperty); set => SetValue(TitleProperty, value); }
        /// <summary>A second, quieter text after the title.</summary>
        public string? Subtitle { get => GetValue(SubtitleProperty); set => SetValue(SubtitleProperty, value); }
        /// <summary>A sentence under the subtitle, for the heading of Chamber and Section.</summary>
        public string? Note { get => GetValue(NoteProperty); set => SetValue(NoteProperty, value); }
        /// <summary>The kanji of the app, for the heading of Section. Empty shows none.</summary>
        public string? Mark { get => GetValue(MarkProperty); set => SetValue(MarkProperty, value); }
        /// <summary>Which of the seven windows it is. System is the one of the computer.</summary>
        public WindowLook Look { get => GetValue(LookProperty); set => SetValue(LookProperty, value); }
        /// <summary>A menu bar after the brand.</summary>
        public object? Menu { get => GetValue(MenuProperty); set => SetValue(MenuProperty, value); }
        /// <summary>Centred in the free space, for a search or command field.</summary>
        public object? Center { get => GetValue(CenterProperty); set => SetValue(CenterProperty, value); }
        /// <summary>The parts of the bar, and controls of your own before the window keys.</summary>
        public Controls Tools { get; } = [];
        /// <summary>A bar under the body.</summary>
        public object? Footer { get => GetValue(FooterProperty); set => SetValue(FooterProperty, value); }
        /// <summary>The app's own side panel, usually a Sidebar. For two to six pages a ViewSwitcher in Tools does the same.</summary>
        public object? Sidebar { get => GetValue(SidebarProperty); set => SetValue(SidebarProperty, value); }
        /// <summary>Which window keys it has: Auto is close alone in Bench, and all three in the others.</summary>
        public WindowKeys Keys { get => GetValue(KeysProperty); set => SetValue(KeysProperty, value); }
        /// <summary>Whether the launcher of Rack shows names beside its icons.</summary>
        public bool IsLauncherWide { get => GetValue(IsLauncherWideProperty); set => SetValue(IsLauncherWideProperty, value); }
        /// <summary>Whether there is a key that minimises.</summary>
        public bool ShowMinimise { get => GetValue(ShowMinimiseProperty); set => SetValue(ShowMinimiseProperty, value); }
        /// <summary>Whether there is a key that maximises and restores.</summary>
        public bool ShowMaximise { get => GetValue(ShowMaximiseProperty); set => SetValue(ShowMaximiseProperty, value); }
        /// <summary>Whether there is a key that closes.</summary>
        public bool ShowClose { get => GetValue(ShowCloseProperty); set => SetValue(ShowCloseProperty, value); }
        /// <summary>Whether there is a key that keeps the window on top.</summary>
        public bool ShowPin { get => GetValue(ShowPinProperty); set => SetValue(ShowPinProperty, value); }
        /// <summary>Whether there is a key for full screen.</summary>
        public bool ShowFullScreen { get => GetValue(ShowFullScreenProperty); set => SetValue(ShowFullScreenProperty, value); }
        /// <summary>Whether there is a key that folds the window to its title bar.</summary>
        public bool ShowCollapse { get => GetValue(ShowCollapseProperty); set => SetValue(ShowCollapseProperty, value); }
        /// <summary>Whether there is a key with places on the screen for the window.</summary>
        public bool ShowSnap { get => GetValue(ShowSnapProperty); set => SetValue(ShowSnapProperty, value); }
        /// <summary>Whether there is a key that folds the sidebar away.</summary>
        public bool ShowPanelKey { get => GetValue(ShowPanelKeyProperty); set => SetValue(ShowPanelKeyProperty, value); }
        /// <summary>The width of the side panel with that Sidebar, or 0 for the one that the window has.</summary>
        public double SidebarWidth { get => GetValue(SidebarWidthProperty); set => SetValue(SidebarWidthProperty, value); }
        /// <summary>Whether the side panel shows.</summary>
        public bool IsSidebarOpen { get => GetValue(IsSidebarOpenProperty); set => SetValue(IsSidebarOpenProperty, value); }
        /// <summary>Whether the eight edges and corners resize the window.</summary>
        public bool EdgeResize { get => GetValue(EdgeResizeProperty); set => SetValue(EdgeResizeProperty, value); }
        /// <summary>Whether the corner grip is drawn.</summary>
        public bool ShowGrip { get => GetValue(ShowGripProperty); set => SetValue(ShowGripProperty, value); }
        /// <summary>Whether the window has the focus.</summary>
        public bool IsActive { get => GetValue(IsActiveProperty); set => SetValue(IsActiveProperty, value); }
        /// <summary>Whether the window is maximised.</summary>
        public bool IsMaximised { get => GetValue(IsMaximisedProperty); set => SetValue(IsMaximisedProperty, value); }
        /// <summary>Whether the window fills the screen.</summary>
        public bool IsFullScreen { get => GetValue(IsFullScreenProperty); set => SetValue(IsFullScreenProperty, value); }
        /// <summary>Whether the window stays on top.</summary>
        public bool IsPinned { get => GetValue(IsPinnedProperty); set => SetValue(IsPinnedProperty, value); }
        /// <summary>Whether the window is folded to its title bar.</summary>
        public bool IsCollapsed { get => GetValue(IsCollapsedProperty); set => SetValue(IsCollapsedProperty, value); }
        /// <summary>Runs with the action when a caption key is pressed, for view models.</summary>
        public ICommand? ActionCommand { get => GetValue(ActionCommandProperty); set => SetValue(ActionCommandProperty, value); }
        /// <summary>Whether the frame wires itself to the window that it sits in.</summary>
        public bool DrivesWindow { get => GetValue(DrivesWindowProperty); set => SetValue(DrivesWindowProperty, value); }

        /// <summary>A press on the title bar's free space: start moving the window.</summary>
        public event Action<PointerPressedEventArgs>? DragRequested;
        /// <summary>A press on an edge, a corner or the grip: start resizing from that edge.</summary>
        public event Action<WindowEdge, PointerPressedEventArgs>? ResizeRequested;
        /// <summary>A key of the window, a place on the screen, or a double-click on the title bar (Maximise or Restore).</summary>
        public event Action<VsWindowRequest>? ActionRequested;

        private VsTitleBar? _bar;
        private VsWindowStage? _stage;
        private Border? _border;
        private IDisposable? _wired;

        /// <summary>Makes a frame.</summary>
        public VsWindowFrame() => UpdateStates();

        /// <summary>Raises <see cref="ActionRequested"/> and runs <see cref="ActionCommand"/>, as a key of the window does.</summary>
        public void Request(VsWindowAction action) => OnAction(this, new(action));

        private void OnAction(object? sender, VsWindowRequest request)
        {
            ActionRequested?.Invoke(request);
            if (ActionCommand is { } c && c.CanExecute(request.Action)) c.Execute(request.Action);
        }

        /// <inheritdoc/>
        protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
        {
            base.OnApplyTemplate(e);
            _border = e.NameScope.Find<Border>("PART_Border");
            _bar = e.NameScope.Find<VsTitleBar>("PART_TitleBar");
            if (_bar != null)
            {
                _bar.ActionRequested += OnAction;
                _bar.PointerPressed += OnBarPressed;
                // What the bar holds are the tools of the frame, now and later.
                void Share() { _bar.Tools.Clear(); _bar.Tools.AddRange(Tools); }
                Tools.CollectionChanged += (_, _) => Share();
                Share();
                _bar.Dressed += DressBorder;
                // The top of a side panel that holds the window keys moves the window too.
                _stage = e.NameScope.Find<VsWindowStage>("PART_Stage");
                _stage?.SetPageCorners(PageCornerRadius);
                _stage?.At(Spot.Lead).PointerPressed += OnBarPressed;
                DressBorder();
            }

            if (e.NameScope.Find<Panel>("PART_Edges") is { } edges)
                foreach (var c in edges.Children)
                    if (c.Tag is string s && Enum.TryParse<WindowEdge>(s, out var edge)) c.PointerPressed += (_, p) => OnEdgePressed(edge, p);
            if (e.NameScope.Find<Control>("PART_Grip") is { } grip) grip.PointerPressed += (_, p) => OnEdgePressed(WindowEdge.SouthEast, p);
        }

        private void DressBorder() { if (_border != null && _bar != null) _border.BorderBrush = _bar.Skin[Hue.Edge]; }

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
            for (var v = e.Source as Visual; v != null && v != sender; v = v.GetVisualParent())
                if (v is Button or TextBox or MenuItem or TabItem or ComboBox or ToggleButton or ListBoxItem or ChromeKey) return;
            if (e.ClickCount == 2)
            {
                if (ShowMaximise && !IsFullScreen) Request(IsMaximised ? VsWindowAction.Restore : VsWindowAction.Maximise);
            }
            else if (!IsFullScreen) DragRequested?.Invoke(e);
            e.Handled = true;
        }

        /// <inheritdoc/>
        protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
        {
            base.OnPropertyChanged(change);
            var p = change.Property;
            if (p == IsMaximisedProperty || p == IsFullScreenProperty || p == IsCollapsedProperty) UpdateStates();
            else if (p == DrivesWindowProperty) Wire();
            else if (p == PageCornerRadiusProperty) _stage?.SetPageCorners(PageCornerRadius);
        }

        /// <inheritdoc/>
        protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
        {
            base.OnAttachedToVisualTree(e);
            Wire();
        }

        /// <inheritdoc/>
        protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
        {
            base.OnDetachedFromVisualTree(e);
            _wired?.Dispose();
            _wired = null;
        }

        // Where the page starts, and whether a dialog keeps the slots of the bar from being used.
        internal double BarHeight => _stage?.BarBottom ?? 0;
        /// <summary>How high the window is when it is rolled up.</summary>
        internal double RolledHeight => (_stage?.RolledHeight ?? 0) + 2;
        internal void Hold(bool on) => _bar?.Hold(on);

        private void Wire()
        {
            _wired?.Dispose();
            _wired = null;
            if (DrivesWindow && TopLevel.GetTopLevel(this) is Window w) _wired = VsChrome.Attach(w, this);
        }

        private void UpdateStates()
        {
            PseudoClasses.Set(":max", IsMaximised);
            PseudoClasses.Set(":full", IsFullScreen);
            PseudoClasses.Set(":collapsed", IsCollapsed);
        }
    }
}
