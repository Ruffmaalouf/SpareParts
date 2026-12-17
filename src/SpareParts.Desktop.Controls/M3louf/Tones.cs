using System;
using System.Windows.Media;

namespace SpareParts.Desktop.Wpf
{
    /// <summary>
    /// Brings the colours that the view models choose for good, bad and careful back to the shop's own green, red and gold.
    /// Greys stay as they are; blue, purple and teal, which the shop does not use, become light steel.
    /// </summary>
    public static class Tones
    {
        private static readonly Brush Good = Solid(0x46, 0xD0, 0x8A);
        private static readonly Brush Bad = Solid(0xFF, 0x5A, 0x40);
        private static readonly Brush Careful = Solid(0xF4, 0xB9, 0x0B);
        private static readonly Brush Steel = Solid(0xC9, 0xCC, 0xD1);

        public static Brush? Match(Brush? brush)
        {
            if (brush is not SolidColorBrush { Color: { A: > 0 } colour })
            {
                return brush;
            }

            var most = Math.Max(colour.R, Math.Max(colour.G, colour.B));
            var least = Math.Min(colour.R, Math.Min(colour.G, colour.B));
            if (most - least < most * 0.14)
            {
                return brush;
            }

            return Hue(colour, most, most - least) switch
            {
                < 24 or > 335 => Bad,
                < 70 => Careful,
                < 165 => Good,
                _ => Steel
            };
        }

        private static double Hue(Color colour, int most, int spread)
        {
            var sixth = most == colour.R ? (double)(colour.G - colour.B) / spread
                : most == colour.G ? ((double)(colour.B - colour.R) / spread) + 2
                : ((double)(colour.R - colour.G) / spread) + 4;
            return ((sixth + 6) % 6) * 60;
        }

        private static Brush Solid(byte red, byte green, byte blue)
        {
            var brush = new SolidColorBrush(Color.FromRgb(red, green, blue));
            brush.Freeze();
            return brush;
        }
    }
}
