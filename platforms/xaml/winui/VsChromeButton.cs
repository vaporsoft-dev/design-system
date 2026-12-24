using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;

// Members whose name says all have no summary.
#pragma warning disable CS1591

namespace Vaporsoft
{
    /// <summary>Which key of the title bar a <see cref="VsChromeButton"/> is. Slot parts (menu items, tool keys) are None.</summary>
    public enum VsChromeKey { None, Minimise, Maximise, Close, Pin, FullScreen, Collapse, Back, MainMenu }

    /// <summary>
    /// The flat button the title bar is built from: caption keys, GNOME plates, menu items, tool keys, the brand
    /// and the command field. It works out its own colours from a few brushes instead of visual states, so one
    /// template serves every look and the window wiring can drive hover and press on keys that Windows owns
    /// (the minimise, maximise and close keys sit in non-client regions and get no XAML pointer input).
    /// <para>Colour order, strongest first: disabled, pressed, hover, unfocused window, on (a pinned key), normal.</para>
    /// Styles: Vs.Chrome.Key, Vs.Chrome.CloseKey and the other Vs.Chrome.* button styles in Vaporsoft.Chrome.xaml.
    /// </summary>
    public class VsChromeButton : Button
    {
        public static readonly DependencyProperty KeyProperty = Reg(nameof(Key), typeof(VsChromeKey), VsChromeKey.None);
        /// <summary>The glyph, a ContentControl template such as Vs.Chrome.Glyph.Close or Vs.Glyph.bell-16.</summary>
        public static readonly DependencyProperty GlyphProperty = Reg(nameof(Glyph), typeof(ControlTemplate), null);
        /// <summary>The glyph shown while <see cref="IsAlt"/> is true (Restore, Exit full screen, Expand).</summary>
        public static readonly DependencyProperty AltGlyphProperty = Reg(nameof(AltGlyph), typeof(ControlTemplate), null);
        public static readonly DependencyProperty IsAltProperty = Reg(nameof(IsAlt), typeof(bool), false);
        public static readonly DependencyProperty GlyphSizeProperty = Reg(nameof(GlyphSize), typeof(double), 12.0);
        /// <summary>The layer laid over the key on hover and press.</summary>
        public static readonly DependencyProperty WashProperty = Reg(nameof(Wash), typeof(Brush), null);
        /// <summary>The wash on press; null keeps <see cref="Wash"/>.</summary>
        public static readonly DependencyProperty PressedWashBrushProperty = Reg(nameof(PressedWashBrush), typeof(Brush), null);
        public static readonly DependencyProperty HoverWashProperty = Reg(nameof(HoverWash), typeof(double), 0.08);
        public static readonly DependencyProperty PressedWashProperty = Reg(nameof(PressedWash), typeof(double), 0.14);
        public static readonly DependencyProperty HoverForegroundProperty = Reg(nameof(HoverForeground), typeof(Brush), null);
        public static readonly DependencyProperty HoverBorderBrushProperty = Reg(nameof(HoverBorderBrush), typeof(Brush), null);
        /// <summary>The glyph colour while <see cref="IsOn"/> (a pinned key, a pressed tool key).</summary>
        public static readonly DependencyProperty OnForegroundProperty = Reg(nameof(OnForeground), typeof(Brush), null);
        public static readonly DependencyProperty InactiveForegroundProperty = Reg(nameof(InactiveForeground), typeof(Brush), null);
        public static readonly DependencyProperty DisabledForegroundProperty = Reg(nameof(DisabledForeground), typeof(Brush), null);
        public static readonly DependencyProperty IsOnProperty = Reg(nameof(IsOn), typeof(bool), false);
        /// <summary>False while the window is in the background. The title bar sets it on every chrome button it holds.</summary>
        public static readonly DependencyProperty IsBarActiveProperty = Reg(nameof(IsBarActive), typeof(bool), true);

        // Worked out from the brushes above; the template binds to these.
        public static readonly DependencyProperty ActualForegroundProperty = Out(nameof(ActualForeground), typeof(Brush));
        public static readonly DependencyProperty ActualBorderBrushProperty = Out(nameof(ActualBorderBrush), typeof(Brush));
        public static readonly DependencyProperty ActualWashProperty = Out(nameof(ActualWash), typeof(Brush));
        public static readonly DependencyProperty WashOpacityProperty = Out(nameof(WashOpacity), typeof(double), 0.0);
        public static readonly DependencyProperty ActualGlyphProperty = Out(nameof(ActualGlyph), typeof(ControlTemplate));
        public static readonly DependencyProperty GlyphVisibilityProperty = Out(nameof(GlyphVisibility), typeof(Visibility), Visibility.Collapsed);
        public static readonly DependencyProperty ContentVisibilityProperty = Out(nameof(ContentVisibility), typeof(Visibility), Visibility.Collapsed);

        public VsChromeKey Key { get => (VsChromeKey)GetValue(KeyProperty); set => SetValue(KeyProperty, value); }
        public ControlTemplate? Glyph { get => (ControlTemplate?)GetValue(GlyphProperty); set => SetValue(GlyphProperty, value); }
        public ControlTemplate? AltGlyph { get => (ControlTemplate?)GetValue(AltGlyphProperty); set => SetValue(AltGlyphProperty, value); }
        public bool IsAlt { get => (bool)GetValue(IsAltProperty); set => SetValue(IsAltProperty, value); }
        public double GlyphSize { get => (double)GetValue(GlyphSizeProperty); set => SetValue(GlyphSizeProperty, value); }
        public Brush? Wash { get => (Brush?)GetValue(WashProperty); set => SetValue(WashProperty, value); }
        public Brush? PressedWashBrush { get => (Brush?)GetValue(PressedWashBrushProperty); set => SetValue(PressedWashBrushProperty, value); }
        public double HoverWash { get => (double)GetValue(HoverWashProperty); set => SetValue(HoverWashProperty, value); }
        public double PressedWash { get => (double)GetValue(PressedWashProperty); set => SetValue(PressedWashProperty, value); }
        public Brush? HoverForeground { get => (Brush?)GetValue(HoverForegroundProperty); set => SetValue(HoverForegroundProperty, value); }
        public Brush? HoverBorderBrush { get => (Brush?)GetValue(HoverBorderBrushProperty); set => SetValue(HoverBorderBrushProperty, value); }
        public Brush? OnForeground { get => (Brush?)GetValue(OnForegroundProperty); set => SetValue(OnForegroundProperty, value); }
        public Brush? InactiveForeground { get => (Brush?)GetValue(InactiveForegroundProperty); set => SetValue(InactiveForegroundProperty, value); }
        public Brush? DisabledForeground { get => (Brush?)GetValue(DisabledForegroundProperty); set => SetValue(DisabledForegroundProperty, value); }
        public bool IsOn { get => (bool)GetValue(IsOnProperty); set => SetValue(IsOnProperty, value); }
        public bool IsBarActive { get => (bool)GetValue(IsBarActiveProperty); set => SetValue(IsBarActiveProperty, value); }
        public Brush? ActualForeground => (Brush?)GetValue(ActualForegroundProperty);
        public Brush? ActualBorderBrush => (Brush?)GetValue(ActualBorderBrushProperty);
        public Brush? ActualWash => (Brush?)GetValue(ActualWashProperty);
        public double WashOpacity => (double)GetValue(WashOpacityProperty);
        public ControlTemplate? ActualGlyph => (ControlTemplate?)GetValue(ActualGlyphProperty);
        public Visibility GlyphVisibility => (Visibility)GetValue(GlyphVisibilityProperty);
        public Visibility ContentVisibility => (Visibility)GetValue(ContentVisibilityProperty);

        private bool _over, _pressed, _ncOver, _ncPressed;

        public VsChromeButton()
        {
            // Foreground, BorderBrush and Content are Button's own: follow them too.
            RegisterPropertyChangedCallback(ForegroundProperty, (_, _) => Update());
            RegisterPropertyChangedCallback(BorderBrushProperty, (_, _) => Update());
            RegisterPropertyChangedCallback(ContentProperty, (_, _) => Update());
            IsEnabledChanged += (_, _) => Update();
            Update();
        }

        /// <summary>Hover and press reported by Windows for a key in a non-client region (see VsChrome).</summary>
        public void SetNonClientPointer(bool over, bool pressed)
        {
            _ncOver = over;
            _ncPressed = pressed;
            Update();
        }

        /// <summary>True while the pointer is over the key, from XAML or from Windows.</summary>
        public bool IsHovered => _over || _ncOver;

        protected override void OnPointerEntered(PointerRoutedEventArgs e) { base.OnPointerEntered(e); _over = true; Update(); }
        protected override void OnPointerExited(PointerRoutedEventArgs e) { base.OnPointerExited(e); _over = false; _pressed = false; Update(); }
        protected override void OnPointerPressed(PointerRoutedEventArgs e) { base.OnPointerPressed(e); _pressed = true; Update(); }
        protected override void OnPointerReleased(PointerRoutedEventArgs e) { base.OnPointerReleased(e); _pressed = false; Update(); }
        protected override void OnPointerCaptureLost(PointerRoutedEventArgs e) { base.OnPointerCaptureLost(e); _pressed = false; Update(); }

        private static void Changed(DependencyObject d, DependencyPropertyChangedEventArgs e) => ((VsChromeButton)d).Update();

        private void Update()
        {
            bool over = _over || _ncOver, pressed = _pressed || _ncPressed;
            Brush? fg = Foreground;
            if (IsOn && OnForeground != null) fg = OnForeground;
            if (!IsBarActive && InactiveForeground != null) fg = InactiveForeground;
            if ((over || pressed) && HoverForeground != null) fg = HoverForeground;
            if (!IsEnabled && DisabledForeground != null) fg = DisabledForeground;
            SetValue(ActualForegroundProperty, fg);
            SetValue(ActualBorderBrushProperty, over && IsEnabled && HoverBorderBrush != null ? HoverBorderBrush : BorderBrush);
            SetValue(ActualWashProperty, pressed && PressedWashBrush != null ? PressedWashBrush : Wash);
            SetValue(WashOpacityProperty, !IsEnabled ? 0.0 : pressed ? PressedWash : over ? HoverWash : 0.0);
            var glyph = IsAlt && AltGlyph != null ? AltGlyph : Glyph;
            SetValue(ActualGlyphProperty, glyph);
            SetValue(GlyphVisibilityProperty, glyph != null ? Visibility.Visible : Visibility.Collapsed);
            SetValue(ContentVisibilityProperty, Content != null ? Visibility.Visible : Visibility.Collapsed);
        }

        private static DependencyProperty Reg(string name, System.Type type, object? value) =>
            DependencyProperty.Register(name, type, typeof(VsChromeButton), new PropertyMetadata(value, Changed));

        private static DependencyProperty Out(string name, System.Type type, object? value = null) =>
            DependencyProperty.Register(name, type, typeof(VsChromeButton), new PropertyMetadata(value));
    }
}
