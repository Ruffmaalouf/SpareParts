using System.Windows;
using System.Windows.Media;

namespace SpareParts.Desktop.Wpf
{
    /// <summary>The page behind every screen: carbon weave under studio light, with a red glow in the top right corner.</summary>
    public sealed class CarbonBackdrop : FrameworkElement
    {
        public static readonly DependencyProperty WeaveProperty = DependencyProperty.Register(
            nameof(Weave), typeof(Brush), typeof(CarbonBackdrop), new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

        private static readonly Brush Ink = Frozen(new SolidColorBrush(Color.FromRgb(5, 5, 6)));

        private static readonly Brush Streaks = Frozen(new LinearGradientBrush(
            new GradientStopCollection
            {
                new(Color.FromArgb(0, 255, 255, 255), 0.18), new(Color.FromArgb(11, 255, 255, 255), 0.30), new(Color.FromArgb(0, 255, 255, 255), 0.44),
                new(Color.FromArgb(0, 255, 255, 255), 0.62), new(Color.FromArgb(8, 255, 255, 255), 0.72), new(Color.FromArgb(0, 255, 255, 255), 0.84)
            },
            new Point(0, 0.1),
            new Point(1, 0.9)));

        private static readonly Brush Dusk = Frozen(new LinearGradientBrush(Color.FromArgb(16, 5, 5, 6), Color.FromArgb(138, 5, 5, 6), 90));

        public CarbonBackdrop()
        {
            IsHitTestVisible = false;
        }

        public Brush? Weave { get => (Brush?)GetValue(WeaveProperty); set => SetValue(WeaveProperty, value); }

        protected override void OnRender(DrawingContext drawingContext)
        {
            var page = new Rect(RenderSize);
            drawingContext.DrawRectangle(Ink, null, page);
            if (Weave != null)
            {
                drawingContext.DrawRectangle(Weave, null, page);
            }

            drawingContext.DrawRectangle(Streaks, null, page);
            drawingContext.DrawRectangle(Light(page.Width * 0.30, page.Height * -0.08, 1100, 520, Color.FromArgb(28, 255, 255, 255)), null, page);
            drawingContext.DrawRectangle(Light(page.Width * 0.96, page.Height * 0.04, 700, 420, Color.FromArgb(36, 238, 51, 32)), null, page);
            drawingContext.DrawRectangle(Dusk, null, page);
        }

        private static Brush Light(double x, double y, double radiusX, double radiusY, Color colour)
            => Frozen(new RadialGradientBrush(
                new GradientStopCollection { new(colour, 0), new(Color.FromArgb(0, colour.R, colour.G, colour.B), 0.66) })
            {
                MappingMode = BrushMappingMode.Absolute,
                Center = new Point(x, y),
                GradientOrigin = new Point(x, y),
                RadiusX = radiusX,
                RadiusY = radiusY
            });

        private static Brush Frozen(Brush brush)
        {
            brush.Freeze();
            return brush;
        }
    }
}
