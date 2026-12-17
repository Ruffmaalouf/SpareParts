using System;
using System.Windows;
using System.Windows.Media;

namespace SpareParts.Desktop.Wpf
{
    /// <summary>The margin dial: a 240-degree rev counter from 0 to 100 percent. Without a value the needle rests at zero.</summary>
    public sealed class MarginGauge : FrameworkElement
    {
        private const double DrawingWidth = 260;
        private const double DrawingHeight = 216;
        private const double Radius = 98;
        private const double StartAngle = 150;
        private const double Sweep = 240;
        private static readonly Point Middle = new(130, 122);

        public static readonly DependencyProperty RatioProperty = DependencyProperty.Register(
            nameof(Ratio), typeof(double?), typeof(MarginGauge), new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

        public static readonly DependencyProperty ScaleFontProperty = DependencyProperty.Register(
            nameof(ScaleFont), typeof(FontFamily), typeof(MarginGauge), new FrameworkPropertyMetadata(new FontFamily("Consolas"), FrameworkPropertyMetadataOptions.AffectsRender));

        private static readonly Brush ScaleText = Solid(255, 0x7B, 0x7F, 0x86);
        private static readonly Brush Idle = Solid(255, 0x5C, 0x5F, 0x66);
        private static readonly Brush Red = Solid(255, 0xEE, 0x33, 0x20);
        private static readonly Brush Glow = Solid(22, 0xEE, 0x33, 0x20);
        private static readonly Brush Arc = Frozen(new LinearGradientBrush(
            new GradientStopCollection { new(Color.FromRgb(0xF4, 0xB9, 0x0B), 0), new(Color.FromRgb(0xEE, 0x33, 0x20), 0.55), new(Color.FromRgb(0xFF, 0x7A, 0x5C), 1) },
            new Point(0, 1),
            new Point(1, 0)));

        public double? Ratio { get => (double?)GetValue(RatioProperty); set => SetValue(RatioProperty, value); }

        public FontFamily ScaleFont { get => (FontFamily)GetValue(ScaleFontProperty); set => SetValue(ScaleFontProperty, value); }

        protected override Size MeasureOverride(Size availableSize) => new(DrawingWidth, DrawingHeight);

        protected override void OnRender(DrawingContext dc)
        {
            var has = Ratio is { } ratio && double.IsFinite(ratio);
            var value = has ? Math.Clamp(Ratio!.Value, 0, 1) : 0;

            dc.PushTransform(new TranslateTransform((ActualWidth - DrawingWidth) / 2, 0));
            DrawTrack(dc, value);
            DrawTicks(dc, value, has);
            DrawNeedle(dc, StartAngle + Sweep * value, has);
            DrawScale(dc, value, has);
            dc.Pop();
        }

        private static void DrawTrack(DrawingContext dc, double value)
        {
            var dots = Line(26, 0.8);
            dots.DashStyle = new DashStyle(new[] { 1.5, 5 }, 0);
            dc.DrawGeometry(null, dots, ArcOf(StartAngle, StartAngle + Sweep, Radius - 46));
            dc.DrawGeometry(null, Line(36, 0.8), ArcOf(StartAngle, StartAngle + Sweep, Radius + 7));
            dc.DrawGeometry(null, Line(23, 7), ArcOf(StartAngle, StartAngle + Sweep, Radius));
            if (value <= 0.004)
            {
                return;
            }

            var at = StartAngle + Sweep * value;
            var lit = ArcOf(StartAngle, at, Radius);
            for (var ring = 5; ring >= 1; ring--)
            {
                dc.DrawGeometry(null, new Pen(Glow, 7 + ring * 5), lit);
            }

            dc.DrawGeometry(null, new Pen(Arc, 7), lit);
            dc.DrawGeometry(null, Line(140, 0.7), ArcOf(StartAngle, at, Radius + 2.6));
        }

        private static void DrawTicks(DrawingContext dc, double value, bool has)
        {
            for (var step = 0; step <= 80; step++)
            {
                var angle = StartAngle + Sweep * step / 80;
                var isMajor = step % 10 == 0;
                var isMiddle = step % 5 == 0;
                var isOn = has && step / 80d <= value + 0.001;
                var strength = !isOn ? 44 : isMajor ? 255 : 204;
                dc.DrawLine(
                    Line((byte)strength, isMajor ? 1.7 : isMiddle ? 1.1 : 0.7),
                    At(angle, Radius - 12),
                    At(angle, Radius - (isMajor ? 27 : isMiddle ? 21 : 17)));
            }
        }

        private static void DrawNeedle(DrawingContext dc, double at, bool has)
        {
            var pointer = new StreamGeometry();
            using (var pen = pointer.Open())
            {
                pen.BeginFigure(At(at, Radius + 9), true, true);
                pen.LineTo(At(at - 3.4, Radius + 19), false, false);
                pen.LineTo(At(at + 3.4, Radius + 19), false, false);
            }

            dc.DrawGeometry(has ? Brushes.White : Idle, null, pointer);
            dc.DrawEllipse(has ? Brushes.White : Solid(255, 0x2A, 0x2A, 0x2D), new Pen(has ? Red : Idle, 2.4), At(at, Radius), 6.2, 6.2);
        }

        private void DrawScale(DrawingContext dc, double value, bool has)
        {
            for (var mark = 0; mark <= 4; mark++)
            {
                // The pointer would cover the number it points at.
                if (Math.Abs(value - mark / 4d) < 0.035 && (has || mark == 0))
                {
                    continue;
                }

                var text = DrawnText.Create(this, (mark * 25).ToString(), ScaleFont, 9, ScaleText);
                var place = At(StartAngle + Sweep * mark / 4, Radius + 19);
                dc.DrawText(text, new Point(place.X - text.Width / 2, place.Y - text.Height / 2));
            }
        }

        private static Point At(double angle, double radius)
            => new(Middle.X + radius * Math.Cos(angle * Math.PI / 180), Middle.Y + radius * Math.Sin(angle * Math.PI / 180));

        private static Geometry ArcOf(double from, double to, double radius)
        {
            var shape = new StreamGeometry();
            using (var pen = shape.Open())
            {
                pen.BeginFigure(At(from, radius), false, false);
                pen.ArcTo(At(to, radius), new Size(radius, radius), 0, to - from > 180, SweepDirection.Clockwise, true, false);
            }

            shape.Freeze();
            return shape;
        }

        private static Pen Line(byte strength, double thickness) => new(Solid(strength, 255, 255, 255), thickness);

        private static Brush Solid(byte alpha, byte red, byte green, byte blue) => Frozen(new SolidColorBrush(Color.FromArgb(alpha, red, green, blue)));

        private static Brush Frozen(Brush brush)
        {
            brush.Freeze();
            return brush;
        }
    }
}
