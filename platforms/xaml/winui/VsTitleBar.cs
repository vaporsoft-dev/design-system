using System;
using System.Collections.Generic;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;

// Members whose name says all have no summary.
#pragma warning disable CS1591

namespace Vaporsoft
{
    /// <summary>The five platform looks of the window chrome, as on the web (.vc--win, --mac, --gnome, --studio, --tool).</summary>
    public enum VsChromeLook { Windows, Mac, Gnome, Studio, Tool }

    /// <summary>What a caption key asks the window to do. The same names as Avalonia's VsWindowAction and the web's vs:window event.</summary>
    public enum VsWindowAction { Minimise, Maximise, Restore, Close, Pin, FullScreen, Collapse }

    /// <summary>
    /// The Vaporsoft title bar for WinUI 3: mark, title and subtitle, slots for a brand, menu, tabs, a centre field and
    /// tools, and square caption keys (pin, full screen, collapse, minimise, maximise, close). The WinUI side of the
    /// web's components/WindowChrome, Avalonia's VsWindowFrame and WPF's Vs.Window.
    /// <para>The bar draws and reports; it never touches the window. It raises <see cref="ActionRequested"/> for the keys
    /// and shows the state it is given in <see cref="IsActive"/>, <see cref="IsMaximised"/>, <see cref="IsFullScreen"/>,
    /// <see cref="IsPinned"/> and <see cref="IsCollapsed"/>. <see cref="VsChrome.Attach"/> wires it to a real Window.</para>
    /// <para><see cref="Look"/> picks one of five templates (WindowsTemplate … ToolTemplate, set by the default style in
    /// Vaporsoft.Chrome.xaml). Every template has the same visual state groups: ActiveStates (Active, Inactive),
    /// WindowStates (Restored, Maximised, FullScreen), PinStates (Unpinned, Pinned), CollapseStates (Expanded, Collapsed)
    /// and KeyGroupStates (KeysIdle, KeysHover; the macOS keys show their glyphs while the group is hovered).</para>
    /// </summary>
    [TemplatePart(Name = "PART_Root", Type = typeof(FrameworkElement))]
    [TemplatePart(Name = "PART_Keys", Type = typeof(FrameworkElement))]
    [TemplateVisualState(GroupName = "ActiveStates", Name = "Active")]
    [TemplateVisualState(GroupName = "ActiveStates", Name = "Inactive")]
    [TemplateVisualState(GroupName = "WindowStates", Name = "Restored")]
    [TemplateVisualState(GroupName = "WindowStates", Name = "Maximised")]
    [TemplateVisualState(GroupName = "WindowStates", Name = "FullScreen")]
    [TemplateVisualState(GroupName = "PinStates", Name = "Unpinned")]
    [TemplateVisualState(GroupName = "PinStates", Name = "Pinned")]
    [TemplateVisualState(GroupName = "CollapseStates", Name = "Expanded")]
    [TemplateVisualState(GroupName = "CollapseStates", Name = "Collapsed")]
    [TemplateVisualState(GroupName = "KeyGroupStates", Name = "KeysIdle")]
    [TemplateVisualState(GroupName = "KeyGroupStates", Name = "KeysHover")]
    public class VsTitleBar : Control
    {
        public static readonly DependencyProperty LookProperty = Reg(nameof(Look), typeof(VsChromeLook), VsChromeLook.Windows, OnLookChanged);
        public static readonly DependencyProperty TitleProperty = Reg(nameof(Title), typeof(string), "", OnTitleChanged);
        public static readonly DependencyProperty SubtitleProperty = Reg(nameof(Subtitle), typeof(string), "", OnPartsChanged);
        /// <summary>The kanji in the app seal. Empty hides the seal.</summary>
        public static readonly DependencyProperty MarkProperty = Reg(nameof(Mark), typeof(string), "仮", OnPartsChanged);
        /// <summary>The title as shown: capitals in the Studio and Tool looks, as on the web.</summary>
        public static readonly DependencyProperty DisplayTitleProperty = Reg(nameof(DisplayTitle), typeof(string), "", null);

        /// <summary>Replaces the seal, title and subtitle (for example a Vs.Chrome.Brand button that opens the app menu).</summary>
        public static readonly DependencyProperty BrandProperty = Reg(nameof(Brand), typeof(object), null, OnPartsChanged);
        /// <summary>A menu bar after the brand (Vs.Chrome.MenuItem buttons, or a MenuBar).</summary>
        public static readonly DependencyProperty MenuProperty = Reg(nameof(Menu), typeof(object), null, OnSlotChanged);
        /// <summary>Tabs after the menu (Vs.Chrome.Tab radio buttons).</summary>
        public static readonly DependencyProperty TabsProperty = Reg(nameof(Tabs), typeof(object), null, OnSlotChanged);
        /// <summary>Centred in the free space, for a search or command field. The space round it stays a drag area.</summary>
        public static readonly DependencyProperty CenterProperty = Reg(nameof(Center), typeof(object), null, OnSlotChanged);
        /// <summary>Tool keys just before the caption keys (Vs.Chrome.ToolKey buttons).</summary>
        public static readonly DependencyProperty ToolsProperty = Reg(nameof(Tools), typeof(object), null, OnSlotChanged);
        /// <summary>The flyout of the GNOME main menu plate.</summary>
        public static readonly DependencyProperty MainMenuFlyoutProperty = Reg(nameof(MainMenuFlyout), typeof(FlyoutBase), null, null);

        public static readonly DependencyProperty ShowMinimiseProperty = Reg(nameof(ShowMinimise), typeof(bool), true, OnPartsChanged);
        public static readonly DependencyProperty ShowMaximiseProperty = Reg(nameof(ShowMaximise), typeof(bool), true, OnPartsChanged);
        public static readonly DependencyProperty ShowCloseProperty = Reg(nameof(ShowClose), typeof(bool), true, OnPartsChanged);
        public static readonly DependencyProperty ShowPinProperty = Reg(nameof(ShowPin), typeof(bool), false, OnPartsChanged);
        public static readonly DependencyProperty ShowFullScreenProperty = Reg(nameof(ShowFullScreen), typeof(bool), false, OnPartsChanged);
        public static readonly DependencyProperty ShowCollapseProperty = Reg(nameof(ShowCollapse), typeof(bool), false, OnPartsChanged);
        /// <summary>The GNOME back plate. Only the GNOME look has it.</summary>
        public static readonly DependencyProperty ShowBackProperty = Reg(nameof(ShowBack), typeof(bool), true, OnPartsChanged);
        /// <summary>The GNOME main menu plate. Only the GNOME look has it.</summary>
        public static readonly DependencyProperty ShowMainMenuProperty = Reg(nameof(ShowMainMenu), typeof(bool), true, OnPartsChanged);

        /// <summary>Focused: the carmine rule and full ink. False is the unfocused look.</summary>
        public static readonly DependencyProperty IsActiveProperty = Reg(nameof(IsActive), typeof(bool), true, OnStateChanged);
        public static readonly DependencyProperty IsMaximisedProperty = Reg(nameof(IsMaximised), typeof(bool), false, OnStateChanged);
        public static readonly DependencyProperty IsFullScreenProperty = Reg(nameof(IsFullScreen), typeof(bool), false, OnStateChanged);
        public static readonly DependencyProperty IsPinnedProperty = Reg(nameof(IsPinned), typeof(bool), false, OnStateChanged);
        /// <summary>Folded to its title bar (tool palettes).</summary>
        public static readonly DependencyProperty IsCollapsedProperty = Reg(nameof(IsCollapsed), typeof(bool), false, OnStateChanged);

        public static readonly DependencyProperty WindowsTemplateProperty = Reg(nameof(WindowsTemplate), typeof(ControlTemplate), null, OnLookChanged);
        public static readonly DependencyProperty MacTemplateProperty = Reg(nameof(MacTemplate), typeof(ControlTemplate), null, OnLookChanged);
        public static readonly DependencyProperty GnomeTemplateProperty = Reg(nameof(GnomeTemplate), typeof(ControlTemplate), null, OnLookChanged);
        public static readonly DependencyProperty StudioTemplateProperty = Reg(nameof(StudioTemplate), typeof(ControlTemplate), null, OnLookChanged);
        public static readonly DependencyProperty ToolTemplateProperty = Reg(nameof(ToolTemplate), typeof(ControlTemplate), null, OnLookChanged);

        public VsChromeLook Look { get => (VsChromeLook)GetValue(LookProperty); set => SetValue(LookProperty, value); }
        public string Title { get => (string)GetValue(TitleProperty); set => SetValue(TitleProperty, value); }
        public string Subtitle { get => (string)GetValue(SubtitleProperty); set => SetValue(SubtitleProperty, value); }
        public string Mark { get => (string)GetValue(MarkProperty); set => SetValue(MarkProperty, value); }
        public string DisplayTitle { get => (string)GetValue(DisplayTitleProperty); private set => SetValue(DisplayTitleProperty, value); }
        public object? Brand { get => GetValue(BrandProperty); set => SetValue(BrandProperty, value); }
        public object? Menu { get => GetValue(MenuProperty); set => SetValue(MenuProperty, value); }
        public object? Tabs { get => GetValue(TabsProperty); set => SetValue(TabsProperty, value); }
        public object? Center { get => GetValue(CenterProperty); set => SetValue(CenterProperty, value); }
        public object? Tools { get => GetValue(ToolsProperty); set => SetValue(ToolsProperty, value); }
        public FlyoutBase? MainMenuFlyout { get => (FlyoutBase?)GetValue(MainMenuFlyoutProperty); set => SetValue(MainMenuFlyoutProperty, value); }
        public bool ShowMinimise { get => (bool)GetValue(ShowMinimiseProperty); set => SetValue(ShowMinimiseProperty, value); }
        public bool ShowMaximise { get => (bool)GetValue(ShowMaximiseProperty); set => SetValue(ShowMaximiseProperty, value); }
        public bool ShowClose { get => (bool)GetValue(ShowCloseProperty); set => SetValue(ShowCloseProperty, value); }
        public bool ShowPin { get => (bool)GetValue(ShowPinProperty); set => SetValue(ShowPinProperty, value); }
        public bool ShowFullScreen { get => (bool)GetValue(ShowFullScreenProperty); set => SetValue(ShowFullScreenProperty, value); }
        public bool ShowCollapse { get => (bool)GetValue(ShowCollapseProperty); set => SetValue(ShowCollapseProperty, value); }
        public bool ShowBack { get => (bool)GetValue(ShowBackProperty); set => SetValue(ShowBackProperty, value); }
        public bool ShowMainMenu { get => (bool)GetValue(ShowMainMenuProperty); set => SetValue(ShowMainMenuProperty, value); }
        public bool IsActive { get => (bool)GetValue(IsActiveProperty); set => SetValue(IsActiveProperty, value); }
        public bool IsMaximised { get => (bool)GetValue(IsMaximisedProperty); set => SetValue(IsMaximisedProperty, value); }
        public bool IsFullScreen { get => (bool)GetValue(IsFullScreenProperty); set => SetValue(IsFullScreenProperty, value); }
        public bool IsPinned { get => (bool)GetValue(IsPinnedProperty); set => SetValue(IsPinnedProperty, value); }
        public bool IsCollapsed { get => (bool)GetValue(IsCollapsedProperty); set => SetValue(IsCollapsedProperty, value); }
        public ControlTemplate? WindowsTemplate { get => (ControlTemplate?)GetValue(WindowsTemplateProperty); set => SetValue(WindowsTemplateProperty, value); }
        public ControlTemplate? MacTemplate { get => (ControlTemplate?)GetValue(MacTemplateProperty); set => SetValue(MacTemplateProperty, value); }
        public ControlTemplate? GnomeTemplate { get => (ControlTemplate?)GetValue(GnomeTemplateProperty); set => SetValue(GnomeTemplateProperty, value); }
        public ControlTemplate? StudioTemplate { get => (ControlTemplate?)GetValue(StudioTemplateProperty); set => SetValue(StudioTemplateProperty, value); }
        public ControlTemplate? ToolTemplate { get => (ControlTemplate?)GetValue(ToolTemplateProperty); set => SetValue(ToolTemplateProperty, value); }

        /// <summary>A caption key was pressed (with the mouse on a key that Windows doesn't own, or with the keyboard).</summary>
        public event EventHandler<VsWindowAction>? ActionRequested;
        /// <summary>The GNOME back plate was pressed.</summary>
        public event EventHandler? BackRequested;
        /// <summary>The template changed and the keys and slots were found again (VsChrome recomputes its regions).</summary>
        public event EventHandler? PartsChanged;

        // Parts of the current template; any may be missing.
        private readonly Dictionary<VsChromeKey, VsChromeButton> _keys = new();
        private readonly List<FrameworkElement> _slots = new();
        private FrameworkElement? _brandBlock, _brandSlot, _seal, _subtitle, _keyGroup;
        private bool _groupOver; // the pointer is over the key group, gaps included (XAML input)

        public VsTitleBar()
        {
            // The default style in Vaporsoft.Chrome.xaml is an implicit style (TargetType="vs:VsTitleBar") that the app
            // merges, so no DefaultStyleKey: WinUI would otherwise look for a Themes/Generic.xaml in this assembly.
            Loaded += (_, _) => { ApplyLook(); UpdateStates(false); };
        }

        /// <summary>The key of a given kind in the current template, or null.</summary>
        public VsChromeButton? GetKey(VsChromeKey key) => _keys.TryGetValue(key, out var b) ? b : null;

        /// <summary>The keys and slots that take clicks themselves; VsChrome marks them Passthrough.</summary>
        public IEnumerable<FrameworkElement> InteractiveParts
        {
            get
            {
                foreach (var s in _slots) yield return s;
                if (_brandSlot != null) yield return _brandSlot;
                foreach (var k in _keys.Values) yield return k;
            }
        }

        /// <summary>Raises <see cref="ActionRequested"/>, as a caption key does.</summary>
        public void Request(VsWindowAction action) => ActionRequested?.Invoke(this, action);

        /// <summary>Hover and press on a key that Windows owns (VsChrome forwards them from InputNonClientPointerSource).</summary>
        public void SetNonClientPointer(VsChromeKey key, bool over, bool pressed)
        {
            GetKey(key)?.SetNonClientPointer(over, pressed);
            UpdateKeyGroup();
        }

        protected override void OnApplyTemplate()
        {
            base.OnApplyTemplate();
            foreach (var k in _keys.Values) k.Click -= OnKeyClick;
            _keys.Clear();
            _slots.Clear();
            if (_keyGroup != null) { _keyGroup.PointerEntered -= OnGroupEntered; _keyGroup.PointerExited -= OnGroupExited; }
            _groupOver = false;

            foreach (var (name, key) in new[] {
                ("PART_Minimise", VsChromeKey.Minimise), ("PART_Maximise", VsChromeKey.Maximise), ("PART_Close", VsChromeKey.Close),
                ("PART_Pin", VsChromeKey.Pin), ("PART_FullScreen", VsChromeKey.FullScreen), ("PART_Collapse", VsChromeKey.Collapse),
                ("PART_Back", VsChromeKey.Back), ("PART_MainMenu", VsChromeKey.MainMenu) })
            {
                if (GetTemplateChild(name) is VsChromeButton b) { _keys[key] = b; b.Click += OnKeyClick; }
            }
            foreach (var name in new[] { "PART_Menu", "PART_Tabs", "PART_Center", "PART_Tools" })
                if (GetTemplateChild(name) is FrameworkElement s) { _slots.Add(s); s.Loaded -= OnSlotLoaded; s.Loaded += OnSlotLoaded; }
            _brandBlock = GetTemplateChild("PART_BrandBlock") as FrameworkElement;
            _brandSlot = GetTemplateChild("PART_BrandSlot") as FrameworkElement;
            _seal = GetTemplateChild("PART_Seal") as FrameworkElement;
            _subtitle = GetTemplateChild("PART_Subtitle") as FrameworkElement;
            _keyGroup = GetTemplateChild("PART_Keys") as FrameworkElement;
            if (_keyGroup != null) { _keyGroup.PointerEntered += OnGroupEntered; _keyGroup.PointerExited += OnGroupExited; }

            UpdateParts();
            UpdateStates(false);
            PartsChanged?.Invoke(this, EventArgs.Empty);
        }

        private void OnKeyClick(object sender, RoutedEventArgs e)
        {
            switch (((VsChromeButton)sender).Key)
            {
                case VsChromeKey.Minimise: Request(VsWindowAction.Minimise); break;
                case VsChromeKey.Maximise: Request(IsMaximised ? VsWindowAction.Restore : VsWindowAction.Maximise); break;
                case VsChromeKey.Close: Request(VsWindowAction.Close); break;
                case VsChromeKey.Pin: Request(VsWindowAction.Pin); break;
                case VsChromeKey.FullScreen: Request(VsWindowAction.FullScreen); break;
                case VsChromeKey.Collapse: Request(VsWindowAction.Collapse); break;
                case VsChromeKey.Back: BackRequested?.Invoke(this, EventArgs.Empty); break;
                // The main menu plate opens MainMenuFlyout through Button.Flyout.
            }
        }

        private void OnGroupEntered(object sender, PointerRoutedEventArgs e) { _groupOver = true; UpdateKeyGroup(); }
        private void OnGroupExited(object sender, PointerRoutedEventArgs e) { _groupOver = false; UpdateKeyGroup(); }

        private void OnSlotLoaded(object sender, RoutedEventArgs e) => MarkSlots();

        // ---------- look, parts and states ----------

        private static void OnLookChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var bar = (VsTitleBar)d;
            bar.ApplyLook();
            bar.UpdateTitle();
        }

        private void ApplyLook()
        {
            var t = Look switch
            {
                VsChromeLook.Mac => MacTemplate,
                VsChromeLook.Gnome => GnomeTemplate,
                VsChromeLook.Studio => StudioTemplate,
                VsChromeLook.Tool => ToolTemplate,
                _ => WindowsTemplate,
            } ?? WindowsTemplate;
            if (t != null && !ReferenceEquals(Template, t)) Template = t;
        }

        private static void OnTitleChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) => ((VsTitleBar)d).UpdateTitle();
        private static void OnPartsChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) => ((VsTitleBar)d).UpdateParts();
        private static void OnSlotChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            // New slot content enters the tree on the next layout pass: mark it then.
            var bar = (VsTitleBar)d;
            bar.DispatcherQueue?.TryEnqueue(bar.MarkSlots);
        }
        private static void OnStateChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) => ((VsTitleBar)d).UpdateStates(true);

        private void UpdateTitle()
        {
            var up = Look is VsChromeLook.Studio or VsChromeLook.Tool;
            DisplayTitle = up ? (Title ?? "").ToUpperInvariant() : Title ?? "";
        }

        /// <summary>Shows the keys and blocks that are switched on, and the brand slot in place of the built-in brand.</summary>
        private void UpdateParts()
        {
            Show(VsChromeKey.Minimise, ShowMinimise);
            Show(VsChromeKey.Maximise, ShowMaximise && !IsFullScreen); // nothing to maximise in full screen
            Show(VsChromeKey.Close, ShowClose);
            Show(VsChromeKey.Pin, ShowPin);
            Show(VsChromeKey.FullScreen, ShowFullScreen);
            Show(VsChromeKey.Collapse, ShowCollapse || Look == VsChromeLook.Tool); // a tool palette always folds
            Show(VsChromeKey.Back, ShowBack);
            Show(VsChromeKey.MainMenu, ShowMainMenu);
            if (_brandBlock != null) _brandBlock.Visibility = Brand == null ? Visibility.Visible : Visibility.Collapsed;
            if (_brandSlot != null) _brandSlot.Visibility = Brand != null ? Visibility.Visible : Visibility.Collapsed;
            if (_seal != null) _seal.Visibility = string.IsNullOrEmpty(Mark) ? Visibility.Collapsed : Visibility.Visible;
            if (_subtitle != null) _subtitle.Visibility = string.IsNullOrEmpty(Subtitle) ? Visibility.Collapsed : Visibility.Visible;
        }

        private void Show(VsChromeKey key, bool on)
        {
            if (GetKey(key) is { } b) b.Visibility = on ? Visibility.Visible : Visibility.Collapsed;
        }

        private void UpdateStates(bool useTransitions)
        {
            // The group order matters only in that each group touches different properties; see the templates.
            VisualStateManager.GoToState(this, IsActive ? "Active" : "Inactive", useTransitions);
            VisualStateManager.GoToState(this, IsFullScreen ? "FullScreen" : IsMaximised ? "Maximised" : "Restored", useTransitions);
            // A pinned key turns carmine only while the window is in use; in the background it drops to mute like the rest.
            VisualStateManager.GoToState(this, IsPinned && IsActive ? "Pinned" : "Unpinned", useTransitions);
            VisualStateManager.GoToState(this, IsCollapsed ? "Collapsed" : "Expanded", useTransitions);
            foreach (var k in _keys.Values) k.IsBarActive = IsActive;
            MarkSlots();
            UpdateKeyGroup();
            UpdateParts();
            UpdateNames();
        }

        /// <summary>The macOS keys show their glyphs while any of them is hovered, and only in the window in use.</summary>
        private void UpdateKeyGroup()
        {
            var hover = _groupOver;
            foreach (var k in _keys.Values) hover |= k.IsHovered;
            VisualStateManager.GoToState(this, hover && IsActive ? "KeysHover" : "KeysIdle", false);
        }

        /// <summary>Tells the chrome buttons in the slots (menu items, tool keys, the brand) whether the window is in use.</summary>
        private void MarkSlots()
        {
            foreach (var s in _slots) Mark(s, IsActive);
            if (_brandSlot != null) Mark(_brandSlot, IsActive);

            static void Mark(DependencyObject o, bool active)
            {
                if (o is VsChromeButton b) b.IsBarActive = active;
                var n = VisualTreeHelper.GetChildrenCount(o);
                for (var i = 0; i < n; i++) Mark(VisualTreeHelper.GetChild(o, i), active);
            }
        }

        private void UpdateNames()
        {
            Name(VsChromeKey.Maximise, IsMaximised ? "Restore" : "Maximise");
            Name(VsChromeKey.FullScreen, IsFullScreen ? "Exit full screen" : "Full screen");
            Name(VsChromeKey.Collapse, IsCollapsed ? "Expand" : "Collapse");
            Name(VsChromeKey.Pin, IsPinned ? "Stop keeping on top" : "Keep on top");
            void Name(VsChromeKey key, string text)
            {
                if (GetKey(key) is not { } b) return;
                AutomationProperties.SetName(b, text);
                ToolTipService.SetToolTip(b, key == VsChromeKey.FullScreen ? text + " · F11" : text);
            }
        }

        private static DependencyProperty Reg(string name, Type type, object? value, PropertyChangedCallback? changed) =>
            DependencyProperty.Register(name, type, typeof(VsTitleBar), new PropertyMetadata(value, changed));
    }
}
