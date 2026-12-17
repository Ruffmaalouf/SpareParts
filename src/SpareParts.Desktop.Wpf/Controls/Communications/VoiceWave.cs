using SpareParts.Desktop.Wpf.ViewModels;
using System;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;

namespace SpareParts.Desktop.Wpf
{
    /// <summary>The shape of a voice note. Click it, or use the arrow keys, to play from another place.</summary>
    public sealed class VoiceWave : FrameworkElement
    {
        private const double BarShare = 0.56;
        private const double SmallestBar = 2.6;
        private static readonly Brush PlayedBrush = Fill(Color.FromRgb(0xFF, 0x6A, 0x4E));
        private static readonly Brush RestBrush = Fill(Color.FromArgb(0x75, 0xFF, 0xFF, 0xFF));

        public static readonly DependencyProperty LevelsProperty = DependencyProperty.Register(
            nameof(Levels), typeof(string), typeof(VoiceWave), new FrameworkPropertyMetadata(string.Empty, FrameworkPropertyMetadataOptions.AffectsRender));

        public static readonly DependencyProperty PlayedProperty = DependencyProperty.Register(
            nameof(Played), typeof(double), typeof(VoiceWave), new FrameworkPropertyMetadata(0d, FrameworkPropertyMetadataOptions.AffectsRender));

        public VoiceWave()
        {
            FlowDirection = FlowDirection.LeftToRight;
            Focusable = true;
            Cursor = Cursors.Hand;
        }

        public string Levels { get => (string)GetValue(LevelsProperty); set => SetValue(LevelsProperty, value); }

        /// <summary>From 0 to 1.</summary>
        public double Played { get => (double)GetValue(PlayedProperty); set => SetValue(PlayedProperty, value); }

        protected override void OnRender(DrawingContext drawingContext)
        {
            // An invisible sheet behind the bars, so a click between two bars counts too.
            drawingContext.DrawRectangle(Brushes.Transparent, null, new Rect(RenderSize));
            var levels = Levels;
            if (levels.Length == 0)
            {
                return;
            }

            var step = ActualWidth / levels.Length;
            for (var index = 0; index < levels.Length; index++)
            {
                var size = Math.Max(SmallestBar, (levels[index] - '0' + 1) / 10d * ActualHeight);
                drawingContext.DrawRoundedRectangle(
                    (index + 0.5) / levels.Length <= Played ? PlayedBrush : RestBrush,
                    null,
                    new Rect(index * step, (ActualHeight - size) / 2, step * BarShare, size),
                    0.8,
                    0.8);
            }

            if (Played > 0)
            {
                drawingContext.DrawRectangle(Brushes.White, null, new Rect(Math.Min(ActualWidth - 2, ActualWidth * Played), 0, 2, ActualHeight));
            }
        }

        protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
        {
            Focus();
            (DataContext as WhatsAppVoiceNoteViewModel)?.Seek(e.GetPosition(this).X / ActualWidth);
            e.Handled = true;
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.Key is Key.Left or Key.Right && DataContext is WhatsAppVoiceNoteViewModel note)
            {
                note.Step(forward: e.Key == Key.Right);
                e.Handled = true;
            }

            base.OnKeyDown(e);
        }

        private static Brush Fill(Color colour)
        {
            var brush = new SolidColorBrush(colour);
            brush.Freeze();
            return brush;
        }
    }
}
