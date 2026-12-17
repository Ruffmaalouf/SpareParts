using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Media;

namespace SpareParts.Desktop.Wpf
{
    /// <summary>The sales trend: a glowing red line over a hatched area, a dot per day, and slanted "peak" and "today" labels.</summary>
    public sealed class TrendChart : FrameworkElement
    {
        private const double DrawingHeight = 244;
        private const double Left = 38;
        private const double Top = 26;
        private const double Base = 204;
        private static readonly CultureInfo English = CultureInfo.GetCultureInfo("en-GB");

        public static readonly DependencyProperty PointsProperty = DependencyProperty.Register(
            nameof(Points), typeof(IReadOnlyList<TrendPoint>), typeof(TrendChart), new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

        public static readonly DependencyProperty SymbolProperty = DependencyProperty.Register(
            nameof(Symbol), typeof(string), typeof(TrendChart), new FrameworkPropertyMetadata(string.Empty, FrameworkPropertyMetadataOptions.AffectsRender));

        public static readonly DependencyProperty AxisFontProperty = DependencyProperty.Register(
            nameof(AxisFont), typeof(FontFamily), typeof(TrendChart), new FrameworkPropertyMetadata(new FontFamily("Consolas"), FrameworkPropertyMetadataOptions.AffectsRender));

        public static readonly DependencyProperty LabelFontProperty = DependencyProperty.Register(
            nameof(LabelFont), typeof(FontFamily), typeof(TrendChart), new FrameworkPropertyMetadata(new FontFamily("Bahnschrift"), FrameworkPropertyMetadataOptions.AffectsRender));

        private static readonly Brush AxisText = Solid(255, 0x7B, 0x7F, 0x86);
        private static readonly Brush TodayText = Solid(255, 0xC3, 0xC7, 0xCC);
        private static readonly Brush Gold = Solid(255, 0xF4, 0xB9, 0x0B);
        private static readonly Brush Red = Solid(255, 0xEE, 0x33, 0x20);
        private static readonly Brush Ink = Solid(255, 0x0B, 0x0B, 0x0C);
        private static readonly Brush HatchFade = Frozen(new LinearGradientBrush(Color.FromArgb(230, 0, 0, 0), Color.FromArgb(0, 0, 0, 0), 90));
        private static readonly Brush Hatch = CreateHatch();

        private static readonly Brush Fill = Frozen(new LinearGradientBrush(
            new GradientStopCollection { new(Color.FromArgb(117, 0xEE, 0x33, 0x20), 0), new(Color.FromArgb(28, 0xEE, 0x33, 0x20), 0.55), new(Color.FromArgb(0, 0xEE, 0x33, 0x20), 1) },
            new Point(0, 0),
            new Point(0, 1)));

        private static readonly Brush LineBrush = Frozen(new LinearGradientBrush(
            new GradientStopCollection { new(Color.FromRgb(0x8F, 0x1A, 0x0F), 0), new(Color.FromRgb(0xEE, 0x33, 0x20), 0.3), new(Color.FromRgb(0xFF, 0x8A, 0x70), 1) },
            new Point(0, 0),
            new Point(1, 0)));

        public IReadOnlyList<TrendPoint>? Points { get => (IReadOnlyList<TrendPoint>?)GetValue(PointsProperty); set => SetValue(PointsProperty, value); }

        public string Symbol { get => (string)GetValue(SymbolProperty); set => SetValue(SymbolProperty, value); }

        public FontFamily AxisFont { get => (FontFamily)GetValue(AxisFontProperty); set => SetValue(AxisFontProperty, value); }

        public FontFamily LabelFont { get => (FontFamily)GetValue(LabelFontProperty); set => SetValue(LabelFontProperty, value); }

        protected override Size MeasureOverride(Size availableSize)
            => new(double.IsInfinity(availableSize.Width) ? 600 : availableSize.Width, DrawingHeight);

        protected override void OnRender(DrawingContext dc)
        {
            var series = Points;
            if (series == null || series.Count == 0 || ActualWidth < 120)
            {
                return;
            }

            var values = series.Select(point => Math.Max(0, point.Value)).ToArray();
            var highest = values.Max();
            var step = NiceStep((highest > 0 ? highest : 1) / 3);
            var full = Math.Max(step * 3, highest) * 1.08;
            var right = ActualWidth - 10;
            var last = values.Length - 1;
            var places = values
                .Select((value, index) => new Point(last == 0 ? (Left + right) / 2 : Left + index * (right - Left) / last, Base - value / full * (Base - Top)))
                .ToArray();

            DrawGrid(dc, series, places, step, full);
            if (highest <= 0)
            {
                var none = DrawnText.Create(this, "NO SALES IN THIS PERIOD", AxisFont, 10.5, AxisText);
                dc.DrawText(none, new Point((Left + right - none.Width) / 2, (Top + Base) / 2));
                return;
            }

            DrawCurve(dc, places);
            DrawMarks(dc, places, values, Array.IndexOf(values, highest));
        }

        private void DrawMarks(DrawingContext dc, Point[] places, double[] values, int peak)
        {
            var last = places.Length - 1;
            for (var index = 0; index < last; index++)
            {
                if (index != peak)
                {
                    dc.DrawEllipse(Ink, new Pen(Solid(255, 0xFF, 0x7A, 0x5C), 1.3), places[index], 2.6, 2.6);
                }
            }

            if (peak != last)
            {
                var down = new Pen(Gold, 0.9) { DashStyle = new DashStyle(new[] { 3.5, 4.5 }, 0) };
                dc.DrawLine(down, places[peak], new Point(places[peak].X, Base));
                dc.DrawEllipse(Solid(41, 0xF4, 0xB9, 0x0B), null, places[peak], 9, 9);
                dc.DrawEllipse(Ink, new Pen(Gold, 1.8), places[peak], 4.2, 4.2);
            }

            var today = places[last];
            dc.DrawLine(new Pen(Solid(89, 255, 255, 255), 0.8), new Point(today.X, Top - 8), new Point(today.X, Base));
            dc.DrawEllipse(Solid(56, 0xEE, 0x33, 0x20), null, today, 13, 13);
            dc.DrawEllipse(null, new Pen(Solid(102, 255, 255, 255), 0.8), today, 7.5, 7.5);
            dc.DrawEllipse(Brushes.White, new Pen(Red, 2.2), today, 4.6, 4.6);
            var taken = DrawLabel(dc, today, peak == last ? $"TODAY · PEAK {Amount(values[last])}" : $"TODAY {Amount(values[last])}", isGold: false, Rect.Empty);
            if (peak != last)
            {
                DrawLabel(dc, places[peak], $"PEAK {Amount(values[peak])}", isGold: true, taken);
            }
        }

        private void DrawGrid(DrawingContext dc, IReadOnlyList<TrendPoint> series, Point[] places, double step, double full)
        {
            var last = places.Length - 1;
            var labelEvery = Math.Max(1, (int)Math.Ceiling(places.Length / 8d));
            for (var index = 0; index <= last; index++)
            {
                var x = places[index].X;
                dc.DrawLine(new Pen(Solid((byte)(index % 2 == 0 ? 17 : 9), 255, 255, 255), 0.8), new Point(x, Top - 8), new Point(x, Base));
                dc.DrawLine(new Pen(Solid(77, 255, 255, 255), 0.8), new Point(x, Base), new Point(x, Base + 5));
                if (index != last && (index % labelEvery != 0 || last - index < labelEvery * 0.6))
                {
                    continue;
                }

                var words = index == last
                    ? "TODAY"
                    : series[index].Date.ToString(index == 0 ? "dd MMM" : "dd", English).ToUpperInvariant();
                var text = DrawnText.Create(this, words, AxisFont, 9.5, index == last ? TodayText : AxisText);
                dc.DrawText(text, new Point(index == last ? x - text.Width : index == 0 ? x : x - text.Width / 2, Base + 12));
            }

            for (var line = 1; line <= 3; line++)
            {
                var y = Base - step * line / full * (Base - Top);
                dc.DrawLine(new Pen(Solid(18, 255, 255, 255), 0.8) { DashStyle = new DashStyle(new[] { 2.5, 6 }, 0) }, new Point(places[0].X, y), new Point(places[last].X, y));
                var text = DrawnText.Create(this, Symbol + Compact(step * line), AxisFont, 9.5, AxisText);
                dc.DrawText(text, new Point(Left - 10 - text.Width, y - text.Height / 2));
            }

            dc.DrawLine(new Pen(Solid(56, 255, 255, 255), 0.8), new Point(places[0].X, Base), new Point(places[last].X, Base));
        }

        private static void DrawCurve(DrawingContext dc, Point[] places)
        {
            var line = Curve(places, isArea: false);
            var area = Curve(places, isArea: true);
            dc.DrawGeometry(Fill, null, area);
            dc.PushOpacityMask(HatchFade);
            dc.DrawGeometry(Hatch, null, area);
            dc.Pop();

            // The glow: the same line a few times, wide and faint to narrow and strong.
            foreach (var (width, strength) in new (double, byte)[] { (16, 14), (11, 22), (7, 40), (4, 90) })
            {
                dc.DrawGeometry(null, Round(Solid(strength, 0xEE, 0x33, 0x20), width), line);
            }

            dc.DrawGeometry(null, Round(LineBrush, 2), line);
            dc.DrawGeometry(null, Round(Solid(140, 255, 255, 255), 0.6), line);
        }

        private static Geometry Curve(Point[] places, bool isArea)
        {
            const double tension = 0.17;
            var shape = new StreamGeometry();
            using (var pen = shape.Open())
            {
                pen.BeginFigure(places[0], isArea, isArea);
                for (var index = 0; index < places.Length - 1; index++)
                {
                    var before = places[Math.Max(0, index - 1)];
                    var from = places[index];
                    var to = places[index + 1];
                    var after = places[Math.Min(places.Length - 1, index + 2)];
                    pen.BezierTo(from + (to - before) * tension, to - (after - from) * tension, to, true, true);
                }

                if (isArea)
                {
                    pen.LineTo(new Point(places[^1].X, Base), false, false);
                    pen.LineTo(new Point(places[0].X, Base), false, false);
                }
            }

            shape.Freeze();
            return shape;
        }

        /// <summary>Draws a label beside its point and returns the room it took. A label that would lie on <paramref name="taken"/> goes above its point instead.</summary>
        private Rect DrawLabel(DrawingContext dc, Point place, string words, bool isGold, Rect taken)
        {
            var text = DrawnText.Create(this, words, LabelFont, 14, isGold ? Gold : Brushes.White, FontWeights.SemiBold, FontStretches.Condensed);
            var width = Math.Max(84, text.Width + 30);
            var x = place.X - width - 14 < Left ? place.X + 12 : place.X - width - 12;
            var y = Math.Max(2, isGold ? place.Y - 12 : place.Y - 40);
            if (!taken.IsEmpty && taken.IntersectsWith(new Rect(x, y, width, 24)))
            {
                x = Math.Max(Left, Math.Min(place.X, taken.Left) - width + 6);
                y = Math.Max(0, place.Y - 36);
            }

            var plate = new StreamGeometry();
            using (var pen = plate.Open())
            {
                pen.BeginFigure(new Point(x + 8, y), true, true);
                pen.LineTo(new Point(x + width, y), true, false);
                pen.LineTo(new Point(x + width - 8, y + 24), true, false);
                pen.LineTo(new Point(x, y + 24), true, false);
            }

            dc.DrawGeometry(
                isGold ? Solid(235, 0x2B, 0x22, 0x0A) : Solid(235, 12, 12, 14),
                new Pen(isGold ? Solid(153, 0xF4, 0xB9, 0x0B) : Solid(102, 255, 255, 255), 0.9),
                plate);
            dc.DrawText(text, new Point(x + (width - text.Width) / 2, y + (24 - text.Height) / 2));
            return new Rect(x, y, width, 24);
        }

        private string Amount(double value) => Symbol + Math.Round(value).ToString("N0", CultureInfo.InvariantCulture);

        private static double NiceStep(double rough)
        {
            var power = Math.Pow(10, Math.Floor(Math.Log10(rough)));
            var unit = rough / power;
            return (unit <= 1 ? 1 : unit <= 2 ? 2 : unit <= 2.5 ? 2.5 : unit <= 5 ? 5 : 10) * power;
        }

        private static string Compact(double value) => value switch
        {
            >= 1e6 => $"{(value / 1e6).ToString("0.#", CultureInfo.InvariantCulture)}M",
            >= 1e3 => $"{(value / 1e3).ToString("0.#", CultureInfo.InvariantCulture)}K",
            _ => value.ToString("0.#", CultureInfo.InvariantCulture)
        };

        private static Pen Round(Brush brush, double width) => new(brush, width) { LineJoin = PenLineJoin.Round, StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round };

        private static Brush CreateHatch() => Frozen(new DrawingBrush(new GeometryDrawing(Solid(87, 0xFF, 0x8A, 0x70), null, new RectangleGeometry(new Rect(0, 0, 1, 4))))
        {
            TileMode = TileMode.Tile,
            Viewport = new Rect(0, 0, 4, 4),
            ViewportUnits = BrushMappingMode.Absolute,
            Viewbox = new Rect(0, 0, 4, 4),
            ViewboxUnits = BrushMappingMode.Absolute
        });

        private static Brush Solid(byte alpha, byte red, byte green, byte blue) => Frozen(new SolidColorBrush(Color.FromArgb(alpha, red, green, blue)));

        private static Brush Frozen(Brush brush)
        {
            brush.Freeze();
            return brush;
        }
    }
}
