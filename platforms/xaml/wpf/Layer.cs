using System;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;

namespace Vaporsoft
{
    /// <summary>
    /// A panel that places children the way CSS places absolutely positioned
    /// boxes. Children with none of the attached properties below sit in the
    /// flow: they fill the layer and give it its size. The rest are placed from
    /// the layer's edges and take no room, so they can overlap the flow, as
    /// badges, dots, rails and backgrounds do.
    ///
    /// Each offset is a length like "8", "-1", "50%" or "50%+21": a share of the
    /// layer's width (Left, Right, BoxWidth, ShiftX) or height (Top, Bottom, BoxHeight,
    /// ShiftY) plus pixels. ShiftX and ShiftY move a child by a share of its own
    /// size, like translate(-50%) in CSS.
    /// </summary>
    public class Layer : Panel
    {
        static DependencyProperty Offset(string name) => DependencyProperty.RegisterAttached(name, typeof(string), typeof(Layer),
            new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsParentArrange | FrameworkPropertyMetadataOptions.AffectsParentMeasure));

        /// <summary>Width over height (CSS aspect-ratio): the layer takes the height that keeps it. 0 for none.</summary>
        public static readonly DependencyProperty RatioProperty = DependencyProperty.Register(nameof(Ratio), typeof(double), typeof(Layer),
            new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsMeasure));
        /// <summary>Width by height, such as 1.6. The layer keeps this shape. 0 takes the size of its content.</summary>
        public double Ratio { get => (double)GetValue(RatioProperty); set => SetValue(RatioProperty, value); }

        /// <summary>Defines the Left property.</summary>
        public static readonly DependencyProperty LeftProperty = Offset("Left");
        /// <summary>Defines the Top property.</summary>
        public static readonly DependencyProperty TopProperty = Offset("Top");
        /// <summary>Defines the Right property.</summary>
        public static readonly DependencyProperty RightProperty = Offset("Right");
        /// <summary>Defines the Bottom property.</summary>
        public static readonly DependencyProperty BottomProperty = Offset("Bottom");
        /// <summary>Defines the BoxWidth property.</summary>
        public static readonly DependencyProperty BoxWidthProperty = Offset("BoxWidth");
        /// <summary>Defines the BoxHeight property.</summary>
        public static readonly DependencyProperty BoxHeightProperty = Offset("BoxHeight");
        /// <summary>Defines the ShiftX property.</summary>
        public static readonly DependencyProperty ShiftXProperty = Offset("ShiftX");
        /// <summary>Defines the ShiftY property.</summary>
        public static readonly DependencyProperty ShiftYProperty = Offset("ShiftY");

        /// <summary>The distance from the left edge of the layer, such as 12, 50% or 50%+21.</summary>
        public static string? GetLeft(DependencyObject c) => (string?)c.GetValue(LeftProperty);
        /// <summary>The distance from the left edge of the layer, such as 12, 50% or 50%+21.</summary>
        public static void SetLeft(DependencyObject c, string? v) => c.SetValue(LeftProperty, v);
        /// <summary>The distance from the top edge.</summary>
        public static string? GetTop(DependencyObject c) => (string?)c.GetValue(TopProperty);
        /// <summary>The distance from the top edge.</summary>
        public static void SetTop(DependencyObject c, string? v) => c.SetValue(TopProperty, v);
        /// <summary>The distance from the right edge.</summary>
        public static string? GetRight(DependencyObject c) => (string?)c.GetValue(RightProperty);
        /// <summary>The distance from the right edge.</summary>
        public static void SetRight(DependencyObject c, string? v) => c.SetValue(RightProperty, v);
        /// <summary>The distance from the bottom edge.</summary>
        public static string? GetBottom(DependencyObject c) => (string?)c.GetValue(BottomProperty);
        /// <summary>The distance from the bottom edge.</summary>
        public static void SetBottom(DependencyObject c, string? v) => c.SetValue(BottomProperty, v);
        /// <summary>The width of the part, in pixels or percent of the layer.</summary>
        public static string? GetBoxWidth(DependencyObject c) => (string?)c.GetValue(BoxWidthProperty);
        /// <summary>The width of the part, in pixels or percent of the layer.</summary>
        public static void SetBoxWidth(DependencyObject c, string? v) => c.SetValue(BoxWidthProperty, v);
        /// <summary>The height of the part, in pixels or percent of the layer.</summary>
        public static string? GetBoxHeight(DependencyObject c) => (string?)c.GetValue(BoxHeightProperty);
        /// <summary>The height of the part, in pixels or percent of the layer.</summary>
        public static void SetBoxHeight(DependencyObject c, string? v) => c.SetValue(BoxHeightProperty, v);
        /// <summary>Moves the part sideways by a share of its own width.</summary>
        public static string? GetShiftX(DependencyObject c) => (string?)c.GetValue(ShiftXProperty);
        /// <summary>Moves the part sideways by a share of its own width.</summary>
        public static void SetShiftX(DependencyObject c, string? v) => c.SetValue(ShiftXProperty, v);
        /// <summary>Moves the part down by a share of its own height.</summary>
        public static string? GetShiftY(DependencyObject c) => (string?)c.GetValue(ShiftYProperty);
        /// <summary>Moves the part down by a share of its own height.</summary>
        public static void SetShiftY(DependencyObject c, string? v) => c.SetValue(ShiftYProperty, v);

        static bool Placed(UIElement c) =>
            GetLeft(c) != null || GetTop(c) != null || GetRight(c) != null || GetBottom(c) != null || GetBoxWidth(c) != null || GetBoxHeight(c) != null;

        /// <summary>"50%+21" of a length of 300 is 171; null stays null.</summary>
        public static double? Resolve(string? value, double of)
        {
            if (string.IsNullOrWhiteSpace(value)) return null;
            double sum = 0;
            var s = value.Replace(" ", "");
            int i = 0;
            while (i < s.Length)
            {
                int j = i + 1;
                while (j < s.Length && s[j] != '+' && s[j] != '-') j++;
                var term = s.Substring(i, j - i);
                sum += term.EndsWith("%")
                    ? double.Parse(term.TrimEnd('%'), CultureInfo.InvariantCulture) / 100 * of
                    : double.Parse(term, CultureInfo.InvariantCulture);
                i = j;
            }
            return sum;
        }

        /// <inheritdoc/>
        protected override Size MeasureOverride(Size available)
        {
            // A kept ratio fixes the height from the width the parent offers.
            if (Ratio > 0 && !double.IsInfinity(available.Width))
                available = new Size(available.Width, available.Width / Ratio);
            double w = 0, h = 0;
            foreach (UIElement c in InternalChildren)
            {
                if (Placed(c)) continue;
                c.Measure(available);
                w = Math.Max(w, c.DesiredSize.Width);
                h = Math.Max(h, c.DesiredSize.Height);
            }
            var box = new Size(double.IsInfinity(available.Width) ? w : Math.Max(w, available.Width), h);
            foreach (UIElement c in InternalChildren)
                if (Placed(c)) c.Measure(Room(c, box));
            return Ratio > 0 && !double.IsInfinity(available.Width) ? available : new Size(w, h);
        }

        static Size Room(UIElement c, Size box)
        {
            double? l = Resolve(GetLeft(c), box.Width), r = Resolve(GetRight(c), box.Width), t = Resolve(GetTop(c), box.Height), b = Resolve(GetBottom(c), box.Height);
            var w = Resolve(GetBoxWidth(c), box.Width) ?? (l != null && r != null ? Math.Max(0, box.Width - l.Value - r.Value) : double.PositiveInfinity);
            var h = Resolve(GetBoxHeight(c), box.Height) ?? (t != null && b != null ? Math.Max(0, box.Height - t.Value - b.Value) : double.PositiveInfinity);
            return new Size(w, h);
        }

        /// <inheritdoc/>
        protected override Size ArrangeOverride(Size size)
        {
            foreach (UIElement c in InternalChildren)
            {
                if (!Placed(c)) { c.Arrange(new Rect(size)); continue; }
                double? l = Resolve(GetLeft(c), size.Width), r = Resolve(GetRight(c), size.Width), t = Resolve(GetTop(c), size.Height), b = Resolve(GetBottom(c), size.Height);
                var room = Room(c, size);
                c.Measure(room);
                var w = double.IsInfinity(room.Width) ? c.DesiredSize.Width : room.Width;
                var h = double.IsInfinity(room.Height) ? c.DesiredSize.Height : room.Height;
                var x = l ?? (r != null ? size.Width - r.Value - w : 0);
                var y = t ?? (b != null ? size.Height - b.Value - h : 0);
                x += Resolve(GetShiftX(c), w) ?? 0;
                y += Resolve(GetShiftY(c), h) ?? 0;
                c.Arrange(new Rect(x, y, w, h));
            }
            return size;
        }
    }
}
