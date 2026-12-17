using System.Windows;
using System.Windows.Documents;
using System.Windows.Media;

namespace SpareParts.Desktop.Wpf
{
    /// <summary>A clock while sending, one tick when sent, two when delivered, two in blue when read.</summary>
    public sealed class MessageTicks : FrameworkElement
    {
        private const double TickWidth = 17;
        private const double TickHeight = 12;
        private static readonly Geometry One = Draw("M3.5,6.5 L6.7,9.7 L13.7,2.3");
        private static readonly Geometry Two = Draw("M1,6.5 L4.2,9.7 L11.2,2.3 M8.2,8.7 L9.2,9.7 L16.2,2.3");
        private static readonly Geometry Clock = Draw("M14,6 A5.4,5.4 0 1 1 3.2,6 A5.4,5.4 0 0 1 14,6 Z M8.6,3.2 V6.2 L10.6,7.4");
        private static readonly Brush ReadBrush = Freeze(new SolidColorBrush(Color.FromRgb(0x5C, 0xC3, 0xF0)));

        public static readonly DependencyProperty StatusProperty = DependencyProperty.Register(
            nameof(Status), typeof(string), typeof(MessageTicks),
            new FrameworkPropertyMetadata(string.Empty, FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender));

        public static readonly DependencyProperty ForegroundProperty = TextElement.ForegroundProperty.AddOwner(
            typeof(MessageTicks), new FrameworkPropertyMetadata(Brushes.White, FrameworkPropertyMetadataOptions.AffectsRender | FrameworkPropertyMetadataOptions.Inherits));

        public string Status { get => (string)GetValue(StatusProperty); set => SetValue(StatusProperty, value); }

        public Brush Foreground { get => (Brush)GetValue(ForegroundProperty); set => SetValue(ForegroundProperty, value); }

        private Geometry? Drawing => Status switch
        {
            "Sending" => Clock,
            "Sent" => One,
            "Delivered" or "Read" => Two,
            _ => null
        };

        protected override Size MeasureOverride(Size availableSize) => Drawing == null ? new Size() : new Size(TickWidth, TickHeight);

        protected override void OnRender(DrawingContext drawingContext)
        {
            if (Drawing is not { } drawing)
            {
                return;
            }

            var pen = new Pen(Status == "Read" ? ReadBrush : Foreground, Status == "Sending" ? 1.1 : 1.5)
            {
                StartLineCap = PenLineCap.Round,
                EndLineCap = PenLineCap.Round,
                LineJoin = PenLineJoin.Round
            };
            drawingContext.DrawGeometry(null, pen, drawing);
        }

        private static Geometry Draw(string path) => Freeze(Geometry.Parse(path));

        private static T Freeze<T>(T item)
            where T : Freezable
        {
            item.Freeze();
            return item;
        }
    }
}
