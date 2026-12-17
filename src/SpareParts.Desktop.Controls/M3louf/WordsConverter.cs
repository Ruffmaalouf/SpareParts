using System;
using System.Globalization;
using System.Text.RegularExpressions;
using System.Windows.Data;

namespace SpareParts.Desktop.Wpf
{
    /// <summary>Puts the spaces back into a column name that came straight from the data: "vehicleMake" reads "vehicle Make".</summary>
    public sealed class WordsConverter : IValueConverter
    {
        private static readonly Regex Seam = new("(?<=[a-z0-9])(?=[A-Z])|(?<=[A-Z])(?=[A-Z][a-z])", RegexOptions.Compiled);

        public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
            => value is string { Length: > 3 } words && !words.Contains(' ') ? Seam.Replace(words, " ") : value;

        public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => Binding.DoNothing;
    }
}
