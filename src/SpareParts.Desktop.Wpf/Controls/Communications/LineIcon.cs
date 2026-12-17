using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Documents;
using System.Windows.Media;

namespace SpareParts.Desktop.Wpf
{
    /// <summary>A thin line icon that takes the colour of the text around it. Same drawings as the website.</summary>
    public sealed class LineIcon : FrameworkElement
    {
        private const double GridSize = 24;

        private static readonly Dictionary<string, Geometry> Drawings = new()
        {
            ["search"] = Draw("M17.5,11 A6.5,6.5 0 1 1 4.5,11 A6.5,6.5 0 0 1 17.5,11 Z M20,20 L15.8,15.8"),
            ["close"] = Draw("M7,7 L17,17 M17,7 L7,17"),
            ["back"] = Draw("M14,7 L9,12 L14,17"),
            ["next"] = Draw("M10,7 L15,12 L10,17"),
            ["user"] = Draw("M15.5,8.5 A3.5,3.5 0 1 1 8.5,8.5 A3.5,3.5 0 0 1 15.5,8.5 Z M5,19.5 C5.7,16.1 8.5,14.5 12,14.5 C15.5,14.5 18.3,16.1 19,19.5"),
            ["camera"] = Draw("M4,8.5 H7.2 L8.8,6 H15.2 L16.8,8.5 H20 V18.5 H4 Z M15.2,13.2 A3.2,3.2 0 1 1 8.8,13.2 A3.2,3.2 0 0 1 15.2,13.2 Z"),
            ["mic"] = Draw("M12,3.5 A2.8,2.8 0 0 1 14.8,6.3 V11.2 A2.8,2.8 0 0 1 9.2,11.2 V6.3 A2.8,2.8 0 0 1 12,3.5 Z M6,11.5 A6,6 0 0 0 18,11.5 M12,17.5 V20.5"),
            ["image"] = Draw("M3.5,5 H20.5 V19 H3.5 Z M10.2,10 A1.5,1.5 0 1 1 7.2,10 A1.5,1.5 0 0 1 10.2,10 Z M4,17.5 L9.2,13.2 L12.5,15.8 L16,12.2 L20.5,16.8"),
            ["zoom"] = Draw("M14,4.5 H19.5 V10 M10,19.5 H4.5 V14 M19,5 L13,11 M5,19 L11,13"),
            ["save"] = Draw("M12,4.5 V14.5 M7.8,10.7 L12,14.8 L16.2,10.7 M5,19.5 H19"),
            ["warn"] = Draw("M12,4 L3.5,19 H20.5 Z M12,10 V14.2 M12,16.6 V16.7"),
            ["video"] = Draw("M4,6.5 H15 V17.5 H4 Z M15,11 L20,8 V16 L15,13"),
            ["file"] = Draw("M6.5,3.5 H13.5 L17.5,7.5 V20.5 H6.5 Z M13.5,3.5 V7.5 H17.5"),
            ["pin"] = Draw("M12,20.5 C12,20.5 18,14.9 18,10 A6,6 0 1 0 6,10 C6,14.9 12,20.5 12,20.5 Z M14,10 A2,2 0 1 1 10,10 A2,2 0 0 1 14,10 Z"),
            ["wait"] = Draw("M19.5,12 A7.5,7.5 0 1 1 4.5,12 A7.5,7.5 0 0 1 19.5,12 Z M12,8 V12.3 L14.8,14"),
            ["home"] = Draw("M4,11.5 L12,5 L20,11.5 M6.5,10 V19 H17.5 V10 M10,19 V14 H14 V19")
        };

        public static readonly DependencyProperty KindProperty = DependencyProperty.Register(
            nameof(Kind), typeof(string), typeof(LineIcon), new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

        public static readonly DependencyProperty ThicknessProperty = DependencyProperty.Register(
            nameof(Thickness), typeof(double), typeof(LineIcon), new FrameworkPropertyMetadata(1.5, FrameworkPropertyMetadataOptions.AffectsRender));

        public static readonly DependencyProperty ForegroundProperty = TextElement.ForegroundProperty.AddOwner(
            typeof(LineIcon), new FrameworkPropertyMetadata(Brushes.White, FrameworkPropertyMetadataOptions.AffectsRender | FrameworkPropertyMetadataOptions.Inherits));

        /// <summary>The name of the drawing; nothing is drawn for a name that is not known.</summary>
        public string? Kind { get => (string?)GetValue(KindProperty); set => SetValue(KindProperty, value); }

        public double Thickness { get => (double)GetValue(ThicknessProperty); set => SetValue(ThicknessProperty, value); }

        public Brush Foreground { get => (Brush)GetValue(ForegroundProperty); set => SetValue(ForegroundProperty, value); }

        protected override void OnRender(DrawingContext drawingContext)
        {
            if (Kind == null || !Drawings.TryGetValue(Kind, out var drawing) || ActualWidth <= 0)
            {
                return;
            }

            var scale = Math.Min(ActualWidth, ActualHeight) / GridSize;
            var pen = new Pen(Foreground, Thickness / scale)
            {
                StartLineCap = PenLineCap.Round,
                EndLineCap = PenLineCap.Round,
                LineJoin = PenLineJoin.Round
            };
            drawingContext.PushTransform(new ScaleTransform(scale, scale));
            drawingContext.DrawGeometry(null, pen, drawing);
            drawingContext.Pop();
        }

        private static Geometry Draw(string path)
        {
            var geometry = Geometry.Parse(path);
            geometry.Freeze();
            return geometry;
        }
    }
}
