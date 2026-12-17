using System;
using System.Windows;
using System.Windows.Media;

namespace SpareParts.Desktop.Wpf
{
    /// <summary>The reply gauge as a thin bar, for windows too small for the side panel.</summary>
    public sealed class ReplyBar : FrameworkElement
    {
        private const int HourCount = 24;
        private const double Gap = 2.5;
        private const double Lean = 2.3;
        private const double BarHeight = 8;
        private static readonly Brush DarkFill = Fill(Color.FromArgb(0x21, 0xFF, 0xFF, 0xFF), Color.FromArgb(0x21, 0xFF, 0xFF, 0xFF));
        private static readonly Brush WhiteFill = Fill(Colors.White, Color.FromRgb(0xA9, 0xAE, 0xB4));
        private static readonly Brush RedFill = Fill(Color.FromRgb(0xFF, 0x6A, 0x4E), Color.FromRgb(0xEE, 0x33, 0x20));

        public static readonly DependencyProperty HoursProperty = DependencyProperty.Register(
            nameof(Hours), typeof(double), typeof(ReplyBar), new FrameworkPropertyMetadata(0d, FrameworkPropertyMetadataOptions.AffectsRender));

        public static readonly DependencyProperty IsLowProperty = DependencyProperty.Register(
            nameof(IsLow), typeof(bool), typeof(ReplyBar), new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.AffectsRender));

        public ReplyBar()
        {
            FlowDirection = FlowDirection.LeftToRight;
            Height = BarHeight;
        }

        public double Hours { get => (double)GetValue(HoursProperty); set => SetValue(HoursProperty, value); }

        public bool IsLow { get => (bool)GetValue(IsLowProperty); set => SetValue(IsLowProperty, value); }

        protected override void OnRender(DrawingContext drawingContext)
        {
            var width = (ActualWidth - Lean - (Gap * (HourCount - 1))) / HourCount;
            if (width <= 0)
            {
                return;
            }

            // The last hour stays lit until the time is over.
            var lit = Math.Max(1, (int)Hours);
            for (var hour = 0; hour < HourCount; hour++)
            {
                var left = hour * (width + Gap);
                var bar = new StreamGeometry();
                using (var context = bar.Open())
                {
                    context.BeginFigure(new Point(left + Lean, 0), isFilled: true, isClosed: true);
                    context.PolyLineTo([new Point(left + Lean + width, 0), new Point(left + width, BarHeight), new Point(left, BarHeight)], isStroked: false, isSmoothJoin: false);
                }

                bar.Freeze();
                drawingContext.DrawGeometry(hour >= lit ? DarkFill : IsLow ? RedFill : WhiteFill, null, bar);
            }
        }

        private static Brush Fill(Color top, Color bottom)
        {
            var brush = new LinearGradientBrush(top, bottom, 90);
            brush.Freeze();
            return brush;
        }
    }
}
