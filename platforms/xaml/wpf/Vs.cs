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
        public static readonly DependencyProperty CornerRadiusProperty = DependencyProperty.RegisterAttached(
            "CornerRadius", typeof(CornerRadius), typeof(Vs), new FrameworkPropertyMetadata(new CornerRadius(0)));
        public static CornerRadius GetCornerRadius(DependencyObject element) => (CornerRadius)element.GetValue(CornerRadiusProperty);
        public static void SetCornerRadius(DependencyObject element, CornerRadius value) => element.SetValue(CornerRadiusProperty, value);

        public static readonly DependencyProperty PlaceholderProperty = DependencyProperty.RegisterAttached(
            "Placeholder", typeof(string), typeof(Vs), new FrameworkPropertyMetadata(null));
        public static string? GetPlaceholder(DependencyObject element) => (string?)element.GetValue(PlaceholderProperty);
        public static void SetPlaceholder(DependencyObject element, string? value) => element.SetValue(PlaceholderProperty, value);

        public static readonly DependencyProperty LeadingProperty = DependencyProperty.RegisterAttached(
            "Leading", typeof(object), typeof(Vs), new FrameworkPropertyMetadata(null));
        public static object? GetLeading(DependencyObject element) => element.GetValue(LeadingProperty);
        public static void SetLeading(DependencyObject element, object? value) => element.SetValue(LeadingProperty, value);

        public static readonly DependencyProperty TrailingProperty = DependencyProperty.RegisterAttached(
            "Trailing", typeof(object), typeof(Vs), new FrameworkPropertyMetadata(null));
        public static object? GetTrailing(DependencyObject element) => element.GetValue(TrailingProperty);
        public static void SetTrailing(DependencyObject element, object? value) => element.SetValue(TrailingProperty, value);
    }
}
