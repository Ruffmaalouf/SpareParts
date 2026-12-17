using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace SpareParts.Desktop.Wpf
{
    /// <summary>A smoked-glass panel with two cut corners, a light-catching edge and the carbon weave showing through.</summary>
    public sealed class CutPanel : Decorator
    {
        private const double EdgeWidth = 1d;

        public static readonly DependencyProperty CutProperty = Register(nameof(Cut), typeof(double), 18d);
        public static readonly DependencyProperty EdgeProperty = Register(nameof(Edge), typeof(Brush), null);
        public static readonly DependencyProperty FillProperty = Register(nameof(Fill), typeof(Brush), null);
        public static readonly DependencyProperty WeaveProperty = Register(nameof(Weave), typeof(Brush), null);
        public static readonly DependencyProperty ShineProperty = Register(nameof(Shine), typeof(Brush), null);

        public double Cut { get => (double)GetValue(CutProperty); set => SetValue(CutProperty, value); }
        public Brush? Edge { get => (Brush?)GetValue(EdgeProperty); set => SetValue(EdgeProperty, value); }
        public Brush? Fill { get => (Brush?)GetValue(FillProperty); set => SetValue(FillProperty, value); }
        public Brush? Weave { get => (Brush?)GetValue(WeaveProperty); set => SetValue(WeaveProperty, value); }
        public Brush? Shine { get => (Brush?)GetValue(ShineProperty); set => SetValue(ShineProperty, value); }

        protected override Size MeasureOverride(Size constraint)
        {
            const double edges = EdgeWidth * 2;
            if (Child == null) return new Size(edges, edges);
            Child.Measure(new Size(Math.Max(0, constraint.Width - edges), Math.Max(0, constraint.Height - edges)));
            return new Size(Child.DesiredSize.Width + edges, Child.DesiredSize.Height + edges);
        }

        protected override Size ArrangeOverride(Size arrangeSize)
        {
            Child?.Arrange(Inner(arrangeSize));
            Clip = Outline(new Rect(arrangeSize), Cut);
            return arrangeSize;
        }

        protected override void OnRender(DrawingContext drawingContext)
        {
            drawingContext.DrawGeometry(Edge, null, Outline(new Rect(RenderSize), Cut));
            var body = Outline(Inner(RenderSize), Cut - 0.4);
            drawingContext.DrawGeometry(Brushes.Black, null, body);
            if (Weave != null)
            {
                drawingContext.PushOpacity(0.5);
                drawingContext.DrawGeometry(Weave, null, body);
                drawingContext.Pop();
            }

            drawingContext.DrawGeometry(Fill, null, body);
            drawingContext.DrawGeometry(Shine, null, body);
        }

        private static Rect Inner(Size size)
            => new(EdgeWidth, EdgeWidth, Math.Max(0, size.Width - (EdgeWidth * 2)), Math.Max(0, size.Height - (EdgeWidth * 2)));

        private static Geometry Outline(Rect rect, double cut)
        {
            var corner = Math.Max(0, Math.Min(cut, Math.Min(rect.Width, rect.Height) / 2));
            var geometry = new StreamGeometry();
            using (var context = geometry.Open())
            {
                context.BeginFigure(rect.TopLeft, isFilled: true, isClosed: true);
                context.LineTo(new Point(rect.Right - corner, rect.Top), true, false);
                context.LineTo(new Point(rect.Right, rect.Top + corner), true, false);
                context.LineTo(rect.BottomRight, true, false);
                context.LineTo(new Point(rect.Left + corner, rect.Bottom), true, false);
                context.LineTo(new Point(rect.Left, rect.Bottom - corner), true, false);
            }

            geometry.Freeze();
            return geometry;
        }

        private static DependencyProperty Register(string name, Type type, object? defaultValue)
            => DependencyProperty.Register(name, type, typeof(CutPanel),
                new FrameworkPropertyMetadata(defaultValue, FrameworkPropertyMetadataOptions.AffectsRender));
    }
}
