using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace SpareParts.Desktop.Wpf
{
    /// <summary>A message bubble with one cut corner: bottom left for the customer, bottom right for the shop.</summary>
    public sealed class ChatBubblePanel : Decorator
    {
        private const double EdgeWidth = 1;
        private const double Cut = 13;

        private static readonly Brush TheirEdge = Gradient(diagonal: true, (0x57FFFFFF, 0), (0x1AFFFFFF, 0.45), (0x12FFFFFF, 1));
        private static readonly Brush TheirFill = Gradient(diagonal: false, (0xFF2A2A2E, 0), (0xFF1D1D20, 1));
        private static readonly Brush MyEdge = Gradient(diagonal: true, (0xBFFF8269, 0), (0x52EE3320, 0.5), (0x8CEE3320, 1));
        private static readonly Brush MyFill = Gradient(diagonal: false, (0xFF5A1D16, 0), (0xFF3C120D, 1));

        public static readonly DependencyProperty IsMineProperty = DependencyProperty.Register(
            nameof(IsMine), typeof(bool), typeof(ChatBubblePanel), new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.AffectsRender));

        public static readonly DependencyProperty PaddingProperty = DependencyProperty.Register(
            nameof(Padding), typeof(Thickness), typeof(ChatBubblePanel), new FrameworkPropertyMetadata(new Thickness(), FrameworkPropertyMetadataOptions.AffectsMeasure));

        public bool IsMine { get => (bool)GetValue(IsMineProperty); set => SetValue(IsMineProperty, value); }

        public Thickness Padding { get => (Thickness)GetValue(PaddingProperty); set => SetValue(PaddingProperty, value); }

        private double Sides => Padding.Left + Padding.Right + (EdgeWidth * 2);

        private double TopAndBottom => Padding.Top + Padding.Bottom + (EdgeWidth * 2);

        protected override Size MeasureOverride(Size constraint)
        {
            if (Child == null)
            {
                return new Size(Sides, TopAndBottom);
            }

            Child.Measure(new Size(Math.Max(0, constraint.Width - Sides), Math.Max(0, constraint.Height - TopAndBottom)));
            return new Size(Child.DesiredSize.Width + Sides, Child.DesiredSize.Height + TopAndBottom);
        }

        protected override Size ArrangeOverride(Size arrangeSize)
        {
            Child?.Arrange(new Rect(
                Padding.Left + EdgeWidth,
                Padding.Top + EdgeWidth,
                Math.Max(0, arrangeSize.Width - Sides),
                Math.Max(0, arrangeSize.Height - TopAndBottom)));
            return arrangeSize;
        }

        protected override void OnRender(DrawingContext drawingContext)
        {
            var outer = new Rect(RenderSize);
            drawingContext.DrawGeometry(IsMine ? MyEdge : TheirEdge, null, Outline(outer, Cut));
            if (outer.Width > EdgeWidth * 2 && outer.Height > EdgeWidth * 2)
            {
                outer.Inflate(-EdgeWidth, -EdgeWidth);
                drawingContext.DrawGeometry(IsMine ? MyFill : TheirFill, null, Outline(outer, Cut - 0.4));
            }
        }

        private Geometry Outline(Rect rect, double cut)
        {
            var geometry = new StreamGeometry();
            using (var context = geometry.Open())
            {
                context.BeginFigure(rect.TopLeft, isFilled: true, isClosed: true);
                context.LineTo(rect.TopRight, true, false);
                if (IsMine)
                {
                    context.LineTo(new Point(rect.Right, rect.Bottom - cut), true, false);
                    context.LineTo(new Point(rect.Right - cut, rect.Bottom), true, false);
                    context.LineTo(rect.BottomLeft, true, false);
                }
                else
                {
                    context.LineTo(rect.BottomRight, true, false);
                    context.LineTo(new Point(rect.Left + cut, rect.Bottom), true, false);
                    context.LineTo(new Point(rect.Left, rect.Bottom - cut), true, false);
                }
            }

            geometry.Freeze();
            return geometry;
        }

        private static Brush Gradient(bool diagonal, params (uint Colour, double Offset)[] stops)
        {
            var brush = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = diagonal ? new Point(1, 1) : new Point(0, 1) };
            foreach (var (colour, offset) in stops)
            {
                brush.GradientStops.Add(new GradientStop(
                    Color.FromArgb((byte)(colour >> 24), (byte)(colour >> 16), (byte)(colour >> 8), (byte)colour), offset));
            }

            brush.Freeze();
            return brush;
        }
    }
}
