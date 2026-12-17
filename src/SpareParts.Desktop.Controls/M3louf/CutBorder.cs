using System;
using System.Windows;
using System.Windows.Media;

namespace SpareParts.Desktop.Wpf
{
    /// <summary>A panel with its top-right and bottom-left corners cut off, like every panel on the website.</summary>
    public sealed class CutBorder : ShapedBorder
    {
        public static readonly DependencyProperty CutProperty = DependencyProperty.Register(
            nameof(Cut), typeof(double), typeof(CutBorder), new FrameworkPropertyMetadata(11d, FrameworkPropertyMetadataOptions.AffectsRender | FrameworkPropertyMetadataOptions.AffectsArrange));

        /// <summary>How much of each corner is cut, in pixels.</summary>
        public double Cut { get => (double)GetValue(CutProperty); set => SetValue(CutProperty, value); }

        protected override Geometry Outline(Size size, double inset)
        {
            double left = inset, top = inset;
            var right = Math.Max(left, size.Width - inset);
            var bottom = Math.Max(top, size.Height - inset);
            // Insetting a 45 degree cut by d shortens it by d * (2 - sqrt 2).
            var cut = Math.Max(0, Math.Min(Cut, Math.Min(size.Width, size.Height) / 2) - (inset * 0.586));
            return Polygon(
                new Point(left, top),
                new Point(right - cut, top),
                new Point(right, top + cut),
                new Point(right, bottom),
                new Point(left + cut, bottom),
                new Point(left, bottom - cut));
        }
    }
}
