using System;
using System.Windows;
using System.Windows.Media;

namespace SpareParts.Desktop.Wpf
{
    /// <summary>A leaning plate, the shape of every button and tag on the website. It stays inside its own box.</summary>
    public sealed class SlantBorder : ShapedBorder
    {
        public static readonly DependencyProperty AngleProperty = DependencyProperty.Register(
            nameof(Angle), typeof(double), typeof(SlantBorder), new FrameworkPropertyMetadata(16d, FrameworkPropertyMetadataOptions.AffectsRender | FrameworkPropertyMetadataOptions.AffectsArrange));

        static SlantBorder()
        {
            ClipContentProperty.OverrideMetadata(typeof(SlantBorder), new FrameworkPropertyMetadata(false));
        }

        /// <summary>How far the sides lean from upright, in degrees.</summary>
        public double Angle { get => (double)GetValue(AngleProperty); set => SetValue(AngleProperty, value); }

        protected override Geometry Outline(Size size, double inset)
        {
            var tangent = Math.Tan(Angle * Math.PI / 180d);
            var lean = Math.Min(size.Height * tangent, size.Width / 2);
            // Along the top and bottom edges, the slanted sides move in by a little more than the inset itself.
            var side = inset / Math.Cos(Angle * Math.PI / 180d);
            var step = inset * tangent;
            return Polygon(
                new Point(lean - step + side, inset),
                new Point(size.Width - step - side, inset),
                new Point(size.Width - lean + step - side, size.Height - inset),
                new Point(step + side, size.Height - inset));
        }
    }
}
