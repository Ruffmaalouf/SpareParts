using System;
using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;

namespace SpareParts.Desktop.Wpf
{
    /// <summary><see cref="Tones"/> for a binding to a view model's brush.</summary>
    public sealed class ToneConverter : IValueConverter
    {
        public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture) => value is Brush brush ? Tones.Match(brush) : value;

        public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => Binding.DoNothing;
    }
}
