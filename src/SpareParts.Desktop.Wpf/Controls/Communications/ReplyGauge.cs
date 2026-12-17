using System;
using System.Windows;
using System.Windows.Media;

namespace SpareParts.Desktop.Wpf
{
    /// <summary>One light for every hour left of WhatsApp's 24-hour reply time.</summary>
    public sealed class ReplyGauge : FrameworkElement
    {
        private const int HourCount = 24;
        private const double Side = 224;
        private const double ShownHeight = 178;
        private const double Start = -210;
        private const double Span = 240;
        private static readonly Pen DarkPen = Line(Color.FromArgb(0x1F, 0xFF, 0xFF, 0xFF), 5.5);
        private static readonly Pen WhitePen = Line(Color.FromRgb(0xEE, 0xF0, 0xF2), 5.5);
        private static readonly Pen WhiteGlow = Line(Color.FromArgb(0x24, 0xFF, 0xFF, 0xFF), 10);
        private static readonly Pen RedPen = Line(Color.FromRgb(0xFF, 0x6A, 0x4E), 5.5);
        private static readonly Pen RedGlow = Line(Color.FromArgb(0x55, 0xEE, 0x33, 0x20), 12);
        private static readonly Pen NeedlePen = Line(Color.FromRgb(0xFF, 0x6A, 0x4E), 2.5);
        private static readonly Pen NeedleGlow = Line(Color.FromArgb(0x50, 0xEE, 0x33, 0x20), 8);
        private static readonly Pen ArcPen = Line(Color.FromArgb(0x1F, 0xFF, 0xFF, 0xFF), 1);

        public static readonly DependencyProperty HoursProperty = DependencyProperty.Register(
            nameof(Hours), typeof(double), typeof(ReplyGauge), new FrameworkPropertyMetadata(0d, FrameworkPropertyMetadataOptions.AffectsRender));

        public static readonly DependencyProperty IsLowProperty = DependencyProperty.Register(
            nameof(IsLow), typeof(bool), typeof(ReplyGauge), new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.AffectsRender));

        public ReplyGauge()
        {
            FlowDirection = FlowDirection.LeftToRight;
            Width = Side;
            Height = ShownHeight;
        }

        public double Hours { get => (double)GetValue(HoursProperty); set => SetValue(HoursProperty, value); }

        public bool IsLow { get => (bool)GetValue(IsLowProperty); set => SetValue(IsLowProperty, value); }

        protected override void OnRender(DrawingContext drawingContext)
        {
            for (var hour = 0; hour < HourCount; hour++)
            {
                var angle = Start + ((hour + 0.5) * Span / HourCount);
                var from = PointAt(84, angle);
                var to = PointAt(103, angle);
                var isLit = hour < (int)Hours;
                if (isLit)
                {
                    drawingContext.DrawLine(IsLow ? RedGlow : WhiteGlow, from, to);
                }

                drawingContext.DrawLine(isLit ? (IsLow ? RedPen : WhitePen) : DarkPen, from, to);
            }

            var arc = new StreamGeometry();
            using (var context = arc.Open())
            {
                context.BeginFigure(PointAt(70, Start), isFilled: false, isClosed: false);
                context.ArcTo(PointAt(70, Start + Span), new Size(70, 70), 0, isLargeArc: true, SweepDirection.Clockwise, isStroked: true, isSmoothJoin: false);
            }

            arc.Freeze();
            drawingContext.DrawGeometry(null, ArcPen, arc);

            var needle = Start + (Hours * Span / HourCount);
            drawingContext.DrawLine(NeedleGlow, PointAt(78, needle), PointAt(108, needle));
            drawingContext.DrawLine(NeedlePen, PointAt(76, needle), PointAt(110, needle));
        }

        private static Point PointAt(double radius, double angle)
        {
            var radians = angle * Math.PI / 180;
            return new Point((Side / 2) + (radius * Math.Cos(radians)), (Side / 2) + (radius * Math.Sin(radians)));
        }

        private static Pen Line(Color colour, double thickness)
        {
            var pen = new Pen(new SolidColorBrush(colour), thickness);
            pen.Freeze();
            return pen;
        }
    }
}
