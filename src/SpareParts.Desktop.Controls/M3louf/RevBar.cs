using System;
using System.Windows;
using System.Windows.Media;

namespace SpareParts.Desktop.Wpf
{
    /// <summary>A rev-counter bar: slanted segments that light up white, then gold, then red as <see cref="Ratio"/> goes from 0 to 1.</summary>
    public sealed class RevBar : FrameworkElement
    {
        private const int Segments = 44;
        private const double SegmentGap = 3;
        private const double BarHeight = 15;
        private const double Lean = 6;

        public static readonly DependencyProperty RatioProperty = DependencyProperty.Register(
            nameof(Ratio), typeof(double), typeof(RevBar), new FrameworkPropertyMetadata(0d, FrameworkPropertyMetadataOptions.AffectsRender));

        private static readonly Brush Off = Frozen(new SolidColorBrush(Color.FromArgb(19, 255, 255, 255)));
        private static readonly Brush Tick = Frozen(new SolidColorBrush(Color.FromArgb(60, 255, 255, 255)));
        private static readonly Brush White = Frozen(new LinearGradientBrush(Color.FromRgb(0xFF, 0xFF, 0xFF), Color.FromRgb(0xAE, 0xB3, 0xB8), 90));
        private static readonly Brush Gold = Frozen(new LinearGradientBrush(Color.FromRgb(0xFF, 0xDC, 0x5A), Color.FromRgb(0xD9, 0x9B, 0x00), 90));
        private static readonly Brush Red = Frozen(new LinearGradientBrush(Color.FromRgb(0xFF, 0x62, 0x48), Color.FromRgb(0xC0, 0x17, 0x0A), 90));

        public double Ratio { get => (double)GetValue(RatioProperty); set => SetValue(RatioProperty, value); }

        protected override Size MeasureOverride(Size availableSize)
            => new(double.IsInfinity(availableSize.Width) ? 300 : availableSize.Width, BarHeight + 10);

        protected override void OnRender(DrawingContext dc)
        {
            var usable = ActualWidth - Lean;
            var width = (usable - SegmentGap * (Segments - 1)) / Segments;
            if (width <= 0)
            {
                return;
            }

            var lit = (int)Math.Round(Segments * Math.Clamp(Ratio, 0, 1));
            for (var index = 0; index < Segments; index++)
            {
                var brush = index >= lit ? Off : index >= Segments * 0.68 ? Red : index >= Segments * 0.52 ? Gold : White;
                dc.DrawGeometry(brush, null, Slant(index * (width + SegmentGap), width));
            }

            for (var step = 0; step <= 20; step++)
            {
                dc.DrawRectangle(Tick, null, new Rect(step * (usable - 1) / 20, BarHeight + 5, 1, 5));
            }
        }

        private static Geometry Slant(double left, double width)
        {
            var shape = new StreamGeometry();
            using (var pen = shape.Open())
            {
                pen.BeginFigure(new Point(left + Lean, 0), true, true);
                pen.LineTo(new Point(left + Lean + width, 0), false, false);
                pen.LineTo(new Point(left + width, BarHeight), false, false);
                pen.LineTo(new Point(left, BarHeight), false, false);
            }

            shape.Freeze();
            return shape;
        }

        private static Brush Frozen(Brush brush)
        {
            brush.Freeze();
            return brush;
        }
    }
}
