using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace SpareParts.Desktop.Wpf
{
    /// <summary>
    /// A normal <see cref="Border"/> that draws itself as a shape with straight cut sides instead of rounded corners.
    /// Background, BorderBrush, BorderThickness and Padding work as usual; CornerRadius is ignored.
    /// </summary>
    public abstract class ShapedBorder : Border
    {
        public static readonly DependencyProperty TextureProperty = DependencyProperty.Register(
            nameof(Texture), typeof(Brush), typeof(ShapedBorder), new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

        public static readonly DependencyProperty SheenProperty = DependencyProperty.Register(
            nameof(Sheen), typeof(Brush), typeof(ShapedBorder), new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

        public static readonly DependencyProperty ClipContentProperty = DependencyProperty.Register(
            nameof(ClipContent), typeof(bool), typeof(ShapedBorder), new FrameworkPropertyMetadata(true, FrameworkPropertyMetadataOptions.AffectsArrange));

        /// <summary>Drawn under the background, for the carbon weave that shows through smoked glass.</summary>
        public Brush? Texture { get => (Brush?)GetValue(TextureProperty); set => SetValue(TextureProperty, value); }

        /// <summary>Drawn over the background, for the light falling on the top edge.</summary>
        public Brush? Sheen { get => (Brush?)GetValue(SheenProperty); set => SetValue(SheenProperty, value); }

        /// <summary>Keeps tables and pictures inside the cut corners.</summary>
        public bool ClipContent { get => (bool)GetValue(ClipContentProperty); set => SetValue(ClipContentProperty, value); }

        /// <summary>The outline, inset by <paramref name="inset"/> on every side.</summary>
        protected abstract Geometry Outline(Size size, double inset);

        protected override void OnRender(DrawingContext dc)
        {
            if (RenderSize.Width <= 0 || RenderSize.Height <= 0)
            {
                return;
            }

            var line = BorderBrush == null ? 0 : BorderThickness.Left;
            var body = Outline(RenderSize, line / 2);
            if (Texture != null)
            {
                dc.DrawGeometry(Texture, null, body);
            }

            dc.DrawGeometry(Background, null, body);
            if (Sheen != null)
            {
                dc.DrawGeometry(Sheen, null, body);
            }

            if (line > 0)
            {
                var pen = new Pen(BorderBrush, line) { LineJoin = PenLineJoin.Miter };
                dc.DrawGeometry(null, pen, body);
            }
        }

        protected override Geometry? GetLayoutClip(Size layoutSlotSize)
        {
            var slot = base.GetLayoutClip(layoutSlotSize);
            if (!ClipContent || RenderSize.Width <= 0 || RenderSize.Height <= 0)
            {
                return slot;
            }

            var shape = Outline(RenderSize, 0);
            return slot == null ? shape : Geometry.Combine(slot, shape, GeometryCombineMode.Intersect, null);
        }

        protected static Geometry Polygon(params Point[] points)
        {
            var geometry = new StreamGeometry();
            using (var context = geometry.Open())
            {
                context.BeginFigure(points[0], isFilled: true, isClosed: true);
                for (var index = 1; index < points.Length; index++)
                {
                    context.LineTo(points[index], isStroked: true, isSmoothJoin: false);
                }
            }

            geometry.Freeze();
            return geometry;
        }
    }
}
