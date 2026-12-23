using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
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
        public static readonly DependencyProperty TextProperty = DependencyProperty.RegisterAttached(
            "Text", typeof(string), typeof(Copy), new PropertyMetadata(null, (d, e) =>
            {
                if (d is not ButtonBase b) return;
                b.Click -= OnClick;
                if (e.NewValue != null) b.Click += OnClick;
            }));
        public static string? GetText(DependencyObject b) => (string?)b.GetValue(TextProperty);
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
        public static readonly DependencyProperty DigitsProperty = DependencyProperty.RegisterAttached(
            "Digits", typeof(bool), typeof(Code), new PropertyMetadata(false, (d, e) =>
            {
                if (d is not TextBox t) return;
                t.TextChanged -= OnChanged;
                if (e.NewValue is true) t.TextChanged += OnChanged;
            }));
        public static bool GetDigits(DependencyObject t) => (bool)t.GetValue(DigitsProperty);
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
}
