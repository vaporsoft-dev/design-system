using System;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace Vaporsoft
{
    /// <summary>
    /// vs:Copy.Text on a Button copies that text when the button is pressed, and
    /// the button's "Copy" label reads "Copied" for a moment, as on the web.
    /// The component snippets set it on the copy buttons of code blocks.
    /// </summary>
    public static class Copy
    {
        /// <summary>Defines the Text property.</summary>
        public static readonly DependencyProperty TextProperty = DependencyProperty.RegisterAttached(
            "Text", typeof(string), typeof(Copy), new PropertyMetadata(null, (d, e) =>
            {
                if (d is not ButtonBase b) return;
                b.Click -= OnClick;
                if (e.NewValue != null) b.Click += OnClick;
            }));
        /// <summary>The text a click on the button copies.</summary>
        public static string? GetText(DependencyObject b) => (string?)b.GetValue(TextProperty);
        /// <summary>The text a click on the button copies.</summary>
        public static void SetText(DependencyObject b, string? v) => b.SetValue(TextProperty, v);

        static void OnClick(object sender, RoutedEventArgs e)
        {
            if (sender is not ButtonBase b || GetText(b) is not { Length: > 0 } text) return;
            try { Clipboard.SetText(text); } catch (System.Runtime.InteropServices.COMException) { return; }
            // The label that says Copy (in any case) says Copied for 1.6 s.
            var label = Descendants(b).OfType<TextBlock>().FirstOrDefault(t => string.Equals(t.Text, "copy", StringComparison.OrdinalIgnoreCase));
            if (label == null) return;
            var was = label.Text;
            label.Text = was == "COPY" ? "COPIED" : "Copied";
            var timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1.6) };
            timer.Tick += (_, _) => { label.Text = was; timer.Stop(); };
            timer.Start();
        }

        internal static System.Collections.Generic.IEnumerable<DependencyObject> Descendants(DependencyObject d)
        {
            for (int i = 0; i < VisualTreeHelper.GetChildrenCount(d); i++)
            {
                var c = VisualTreeHelper.GetChild(d, i);
                yield return c;
                foreach (var x in Descendants(c)) yield return x;
            }
        }
    }

    /// <summary>
    /// vs:Code.Digits on the hidden TextBox of a code input: it takes digits
    /// only, and shows each one in the code's boxes (the empty, box-shaped
    /// Borders beside it), as the web's one-time-code field does.
    /// </summary>
    public static class Code
    {
        /// <summary>Defines the Digits property.</summary>
        public static readonly DependencyProperty DigitsProperty = DependencyProperty.RegisterAttached(
            "Digits", typeof(bool), typeof(Code), new PropertyMetadata(false, (d, e) =>
            {
                if (d is not TextBox t) return;
                t.TextChanged -= OnChanged;
                if (e.NewValue is true) t.TextChanged += OnChanged;
            }));
        /// <summary>Whether the text box takes digits only and shows them in its boxes.</summary>
        public static bool GetDigits(DependencyObject t) => (bool)t.GetValue(DigitsProperty);
        /// <summary>Whether the text box takes digits only and shows them in its boxes.</summary>
        public static void SetDigits(DependencyObject t, bool v) => t.SetValue(DigitsProperty, v);

        static void OnChanged(object sender, TextChangedEventArgs e)
        {
            if (sender is not TextBox box) return;
            var digits = new string((box.Text ?? "").Where(char.IsDigit).ToArray());
            if (digits != box.Text) { box.Text = digits; box.CaretIndex = digits.Length; return; }
            if (VisualTreeHelper.GetParent(box) is not UIElement host) return;
            var cells = Copy.Descendants(host).OfType<Border>()
                .Where(c => !IsInside(c, box) && (c.Child == null || c.Tag as string == "vs-digit") && c.ActualHeight >= c.ActualWidth && c.ActualHeight > 16)
                .OrderBy(c => c.TranslatePoint(default, host).X).ToList();
            for (int i = 0; i < cells.Count; i++)
            {
                if (i >= digits.Length) { cells[i].Child = null; cells[i].Tag = null; continue; }
                if (cells[i].Child is not TextBlock tb)
                {
                    tb = new TextBlock { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, FontSize = Math.Round(cells[i].ActualHeight * 0.42) };
                    if (box.TryFindResource("Vs.Font.Mono") is FontFamily f) tb.FontFamily = f;
                    if (box.TryFindResource("Vs.Brush.Ink") is Brush b) tb.Foreground = b;
                    cells[i].Child = tb;
                    cells[i].Tag = "vs-digit";
                }
                tb.Text = digits[i].ToString();
            }
        }

        static bool IsInside(DependencyObject d, DependencyObject ancestor)
        {
            for (var p = d; p != null; p = VisualTreeHelper.GetParent(p)) if (p == ancestor) return true;
            return false;
        }
    }

    /// <summary>
    /// vs:Disclosure.IsOpen on a Button opens and closes the element after it
    /// (an accordion section), on click and on Enter or Space; parts of the
    /// button with vs:Disclosure.Turn (a chevron) turn that many degrees while
    /// it is open, as on the web.
    /// </summary>
    public static class Disclosure
    {
        /// <summary>Defines the IsOpen property.</summary>
        public static readonly DependencyProperty IsOpenProperty = DependencyProperty.RegisterAttached(
            "IsOpen", typeof(bool?), typeof(Disclosure), new PropertyMetadata(null, (d, e) =>
            {
                if (d is not ButtonBase b) return;
                if (e.OldValue == null) b.Click += (_, _) => SetIsOpen(b, !(GetIsOpen(b) ?? false));
                else Apply(b);
            }));
        /// <summary>Whether the section after the heading is open. Null leaves the control alone.</summary>
        public static bool? GetIsOpen(DependencyObject b) => (bool?)b.GetValue(IsOpenProperty);
        /// <summary>Whether the section after the heading is open. Null leaves the control alone.</summary>
        public static void SetIsOpen(DependencyObject b, bool? v) => b.SetValue(IsOpenProperty, v);

        /// <summary>Defines the Turn property.</summary>
        public static readonly DependencyProperty TurnProperty = DependencyProperty.RegisterAttached("Turn", typeof(double?), typeof(Disclosure), new PropertyMetadata(null));
        /// <summary>How many degrees the part turns while its section is open.</summary>
        public static double? GetTurn(DependencyObject c) => (double?)c.GetValue(TurnProperty);
        /// <summary>How many degrees the part turns while its section is open.</summary>
        public static void SetTurn(DependencyObject c, double? v) => c.SetValue(TurnProperty, v);

        static void Apply(ButtonBase b)
        {
            var open = GetIsOpen(b) ?? false;
            if (b.Parent is Panel p)
            {
                var i = p.Children.IndexOf(b);
                if (i >= 0 && i + 1 < p.Children.Count) p.Children[i + 1].Visibility = open ? Visibility.Visible : Visibility.Collapsed;
            }
            foreach (var c in Copy.Descendants(b).OfType<UIElement>().Append(b))
                if (GetTurn(c) is double t) c.RenderTransform = open ? new RotateTransform(t) : Transform.Identity;
        }
    }

    /// <summary>
    /// vs:Tags.Input on the TextBox of a tag field (its chips are an ItemsControl
    /// of strings in vs:Vs.Leading): Enter or a comma adds what was typed, unless
    /// that tag is already there; Backspace in an empty field removes the last
    /// tag; a chip's button removes its tag. As the page script does on the web.
    /// </summary>
    public static class Tags
    {
        /// <summary>Defines the Input property.</summary>
        public static readonly DependencyProperty InputProperty = DependencyProperty.RegisterAttached(
            "Input", typeof(bool), typeof(Tags), new PropertyMetadata(false, (d, e) =>
            {
                if (d is not TextBox box || e.NewValue is not true) return;
                box.PreviewKeyDown += OnKey;
                box.PreviewTextInput += OnText;
                box.Loaded += (_, _) =>
                {
                    if (List(box) is { } list && list.Tag as string != "vs-tags")
                    {
                        list.Tag = "vs-tags";
                        list.AddHandler(ButtonBase.ClickEvent, new RoutedEventHandler((_, a) =>
                        {
                            if (a.OriginalSource is FrameworkElement c && c.DataContext is string tag) { list.Items.Remove(tag); box.Focus(); a.Handled = true; }
                        }));
                    }
                };
            }));
        /// <summary>Whether the text box adds a tag on Enter or a comma.</summary>
        public static bool GetInput(DependencyObject t) => (bool)t.GetValue(InputProperty);
        /// <summary>Whether the text box adds a tag on Enter or a comma.</summary>
        public static void SetInput(DependencyObject t, bool v) => t.SetValue(InputProperty, v);

        static ItemsControl? List(TextBox box) => Vs.GetLeading(box) as ItemsControl;

        /// <summary>Adds a tag to the list of a tag field. False when it is empty or already there.</summary>
        public static bool Add(TextBox box, string text)
        {
            text = text.Replace(",", "").Trim();
            if (List(box) is not { } list || text.Length == 0 || list.Items.OfType<string>().Any(t => string.Equals(t, text, StringComparison.OrdinalIgnoreCase))) return false;
            list.Items.Add(text);
            return true;
        }

        static void OnKey(object sender, System.Windows.Input.KeyEventArgs e)
        {
            if (sender is not TextBox box) return;
            if (e.Key == System.Windows.Input.Key.Enter && !string.IsNullOrWhiteSpace(box.Text)) { Add(box, box.Text); box.Text = ""; e.Handled = true; }
            else if (e.Key == System.Windows.Input.Key.Back && string.IsNullOrEmpty(box.Text) && List(box) is { } list && list.Items.Count > 0) { list.Items.RemoveAt(list.Items.Count - 1); e.Handled = true; }
        }

        static void OnText(object sender, System.Windows.Input.TextCompositionEventArgs e)
        {
            if (sender is not TextBox box || e.Text != ",") return;
            if (!string.IsNullOrWhiteSpace(box.Text)) { Add(box, box.Text); box.Text = ""; }
            e.Handled = true;
        }
    }

    /// <summary>The room before a row of a TreeView, by how deep it is, and whether the focus came to it from the keyboard. Used by its template.</summary>
    public sealed class TreeIndent : IValueConverter
    {
        /// <summary>The converter.</summary>
        public static readonly TreeIndent Of = new();

        static readonly DependencyPropertyKey ByKeysKey = DependencyProperty.RegisterAttachedReadOnly("ByKeys", typeof(bool), typeof(TreeIndent), new PropertyMetadata(false));
        /// <summary>Defines the ByKeys property.</summary>
        public static readonly DependencyProperty ByKeysProperty = ByKeysKey.DependencyProperty;
        /// <summary>Whether the last focus came from the keyboard.</summary>
        public static bool GetByKeys(DependencyObject item) => (bool)item.GetValue(ByKeysProperty);

        static TreeIndent() => EventManager.RegisterClassHandler(typeof(TreeViewItem), UIElement.GotKeyboardFocusEvent, new KeyboardFocusChangedEventHandler((sender, e) =>
        {
            if (sender == e.OriginalSource) ((DependencyObject)sender).SetValue(ByKeysKey, InputManager.Current.MostRecentInputDevice is KeyboardDevice);
        }), true);

        /// <inheritdoc/>
        public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            var depth = 0;
            for (var item = value as TreeViewItem; item != null && ItemsControl.ItemsControlFromItemContainer(item) is TreeViewItem above; item = above) depth++;
            return new Thickness(depth * 16, 0, 0, 0);
        }

        /// <inheritdoc/>
        public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => throw new NotSupportedException();
    }
}
