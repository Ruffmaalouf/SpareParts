using System;
using System.Windows;
using System.Windows.Documents;
using System.Windows.Media;

namespace SpareParts.Desktop.Wpf
{
    /// <summary>A line icon from <see cref="M3IconSet"/> in the colour of the text around it. Takes no room without a name.</summary>
    public sealed class M3Icon : FrameworkElement
    {
        private const double GridSize = 24;

        public static readonly DependencyProperty KindProperty = DependencyProperty.Register(
            nameof(Kind), typeof(string), typeof(M3Icon), new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender));

        public static readonly DependencyProperty SizeProperty = DependencyProperty.Register(
            nameof(Size), typeof(double), typeof(M3Icon), new FrameworkPropertyMetadata(20d, FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender));

        public static readonly DependencyProperty ThicknessProperty = DependencyProperty.Register(
            nameof(Thickness), typeof(double), typeof(M3Icon), new FrameworkPropertyMetadata(1.5, FrameworkPropertyMetadataOptions.AffectsRender));

        public static readonly DependencyProperty ForegroundProperty = TextElement.ForegroundProperty.AddOwner(
            typeof(M3Icon), new FrameworkPropertyMetadata(Brushes.White, FrameworkPropertyMetadataOptions.AffectsRender | FrameworkPropertyMetadataOptions.Inherits));

        public string? Kind { get => (string?)GetValue(KindProperty); set => SetValue(KindProperty, value); }

        /// <summary>Width and height of the 24 x 24 drawing on screen.</summary>
        public double Size { get => (double)GetValue(SizeProperty); set => SetValue(SizeProperty, value); }

        /// <summary>Line width on the 24 x 24 grid, so it shrinks with the icon as it does on the website.</summary>
        public double Thickness { get => (double)GetValue(ThicknessProperty); set => SetValue(ThicknessProperty, value); }

        public Brush Foreground { get => (Brush)GetValue(ForegroundProperty); set => SetValue(ForegroundProperty, value); }

        protected override Size MeasureOverride(Size availableSize)
            => M3IconSet.Find(Kind) == null ? default : new Size(Size, Size);

        protected override void OnRender(DrawingContext drawingContext)
        {
            var drawing = M3IconSet.Find(Kind);
            if (drawing == null)
            {
                return;
            }

            var scale = Size / GridSize;
            var pen = new Pen(Foreground, Thickness)
            {
                StartLineCap = PenLineCap.Round,
                EndLineCap = PenLineCap.Round,
                LineJoin = PenLineJoin.Round
            };
            drawingContext.PushTransform(new TranslateTransform(Math.Max(0, (ActualWidth - Size) / 2), Math.Max(0, (ActualHeight - Size) / 2)));
            drawingContext.PushTransform(new ScaleTransform(scale, scale));
            drawingContext.DrawGeometry(null, pen, drawing.Lines);
            if (drawing.Spots != null)
            {
                drawingContext.DrawGeometry(Foreground, null, drawing.Spots);
            }

            drawingContext.Pop();
            drawingContext.Pop();
        }
    }
}
