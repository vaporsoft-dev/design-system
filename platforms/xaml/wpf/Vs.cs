using System.Windows;

namespace Vaporsoft
{
    /// <summary>
    /// Attached properties the Vaporsoft control templates read, for what
    /// WPF controls have no property of their own:
    ///   vs:Vs.CornerRadius  a button in a group squares its inner corners;
    ///   vs:Vs.Placeholder   the hint a text field shows while it is empty;
    ///   vs:Vs.Leading, vs:Vs.Trailing  an icon or key hint inside a text field.
    /// xmlns:vs="clr-namespace:Vaporsoft;assembly=Vaporsoft.DesignSystem.Wpf"
    /// </summary>
    public static class Vs
    {
        /// <summary>Defines the CornerRadius property.</summary>
        public static readonly DependencyProperty CornerRadiusProperty = DependencyProperty.RegisterAttached(
            "CornerRadius", typeof(CornerRadius), typeof(Vs), new FrameworkPropertyMetadata(new CornerRadius(0)));
        /// <summary>The corners of the control.</summary>
        public static CornerRadius GetCornerRadius(DependencyObject element) => (CornerRadius)element.GetValue(CornerRadiusProperty);
        /// <summary>The corners of the control.</summary>
        public static void SetCornerRadius(DependencyObject element, CornerRadius value) => element.SetValue(CornerRadiusProperty, value);

        /// <summary>Defines the Placeholder property.</summary>
        public static readonly DependencyProperty PlaceholderProperty = DependencyProperty.RegisterAttached(
            "Placeholder", typeof(string), typeof(Vs), new FrameworkPropertyMetadata(null));
        /// <summary>The hint a text field shows while it is empty.</summary>
        public static string? GetPlaceholder(DependencyObject element) => (string?)element.GetValue(PlaceholderProperty);
        /// <summary>The hint a text field shows while it is empty.</summary>
        public static void SetPlaceholder(DependencyObject element, string? value) => element.SetValue(PlaceholderProperty, value);

        /// <summary>Defines the Leading property.</summary>
        public static readonly DependencyProperty LeadingProperty = DependencyProperty.RegisterAttached(
            "Leading", typeof(object), typeof(Vs), new FrameworkPropertyMetadata(null));
        /// <summary>What stands inside a text field before the text, such as an icon.</summary>
        public static object? GetLeading(DependencyObject element) => element.GetValue(LeadingProperty);
        /// <summary>What stands inside a text field before the text, such as an icon.</summary>
        public static void SetLeading(DependencyObject element, object? value) => element.SetValue(LeadingProperty, value);

        /// <summary>Defines the Trailing property.</summary>
        public static readonly DependencyProperty TrailingProperty = DependencyProperty.RegisterAttached(
            "Trailing", typeof(object), typeof(Vs), new FrameworkPropertyMetadata(null));
        /// <summary>What stands inside a text field after the text, such as a key hint.</summary>
        public static object? GetTrailing(DependencyObject element) => element.GetValue(TrailingProperty);
        /// <summary>What stands inside a text field after the text, such as a key hint.</summary>
        public static void SetTrailing(DependencyObject element, object? value) => element.SetValue(TrailingProperty, value);
    }
}
