using System.Windows;

namespace Vaporsoft
{
    /// <summary>
    /// Attached properties the Vaporsoft control templates read. WPF controls
    /// have no CornerRadius of their own, so a button in a group can square
    /// its inner corners with vs:Vs.CornerRadius="2,0,0,2".
    /// xmlns:vs="clr-namespace:Vaporsoft;assembly=Vaporsoft.DesignSystem.Wpf"
    /// </summary>
    public static class Vs
    {
        public static readonly DependencyProperty CornerRadiusProperty = DependencyProperty.RegisterAttached(
            "CornerRadius", typeof(CornerRadius), typeof(Vs), new FrameworkPropertyMetadata(new CornerRadius(0)));

        public static CornerRadius GetCornerRadius(DependencyObject element) => (CornerRadius)element.GetValue(CornerRadiusProperty);
        public static void SetCornerRadius(DependencyObject element, CornerRadius value) => element.SetValue(CornerRadiusProperty, value);
    }
}
