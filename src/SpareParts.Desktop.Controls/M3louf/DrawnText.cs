using System.Globalization;
using System.Windows;
using System.Windows.Media;

namespace SpareParts.Desktop.Wpf
{
    /// <summary>Text for the drawn charts.</summary>
    internal static class DrawnText
    {
        public static FormattedText Create(Visual owner, string text, FontFamily font, double size, Brush brush, FontWeight? weight = null, FontStretch? stretch = null)
            => new(
                text,
                CultureInfo.InvariantCulture,
                FlowDirection.LeftToRight,
                new Typeface(font, FontStyles.Normal, weight ?? FontWeights.Normal, stretch ?? FontStretches.Normal),
                size,
                brush,
                VisualTreeHelper.GetDpi(owner).PixelsPerDip);
    }
}
