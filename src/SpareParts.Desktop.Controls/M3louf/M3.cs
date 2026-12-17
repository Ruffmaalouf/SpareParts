using System.Windows;

namespace SpareParts.Desktop.Wpf
{
    /// <summary>Small extras that the M3LOUF styles read from the control they dress.</summary>
    public static class M3
    {
        /// <summary>The line icon in front of a button's words, by its <see cref="M3IconSet"/> name.</summary>
        public static readonly DependencyProperty IconProperty = DependencyProperty.RegisterAttached(
            "Icon", typeof(string), typeof(M3), new FrameworkPropertyMetadata(null));

        public static string? GetIcon(DependencyObject element) => (string?)element.GetValue(IconProperty);

        public static void SetIcon(DependencyObject element, string? value) => element.SetValue(IconProperty, value);

        /// <summary>The faint words in an empty text field.</summary>
        public static readonly DependencyProperty HintProperty = DependencyProperty.RegisterAttached(
            "Hint", typeof(string), typeof(M3), new FrameworkPropertyMetadata(null));

        public static string? GetHint(DependencyObject element) => (string?)element.GetValue(HintProperty);

        public static void SetHint(DependencyObject element, string? value) => element.SetValue(HintProperty, value);
    }
}
