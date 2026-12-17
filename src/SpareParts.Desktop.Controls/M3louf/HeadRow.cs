using System;
using System.Windows;
using System.Windows.Controls;

namespace SpareParts.Desktop.Wpf
{
    /// <summary>A title on the left and its buttons on the right. The title keeps enough room to be read; the buttons wrap into a second line before they squeeze it.</summary>
    public sealed class HeadRow : Panel
    {
        public static readonly DependencyProperty KeepProperty = DependencyProperty.Register(
            nameof(Keep), typeof(double), typeof(HeadRow), new FrameworkPropertyMetadata(400d, FrameworkPropertyMetadataOptions.AffectsMeasure));

        /// <summary>The width the title never gives up to the buttons, unless it needs less.</summary>
        public double Keep { get => (double)GetValue(KeepProperty); set => SetValue(KeepProperty, value); }

        private UIElement? Words => InternalChildren.Count > 0 ? InternalChildren[0] : null;

        private UIElement? Buttons => InternalChildren.Count > 1 ? InternalChildren[1] : null;

        protected override Size MeasureOverride(Size availableSize)
        {
            if (Words is null)
            {
                return default;
            }

            Words.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            if (Buttons is null || double.IsInfinity(availableSize.Width))
            {
                Buttons?.Measure(availableSize);
            }
            else
            {
                var kept = Math.Min(Keep, Words.DesiredSize.Width);
                Buttons.Measure(new Size(Math.Max(0, availableSize.Width - kept), double.PositiveInfinity));
                Words.Measure(new Size(Math.Max(0, availableSize.Width - Buttons.DesiredSize.Width), double.PositiveInfinity));
            }

            var buttons = Buttons?.DesiredSize ?? default;
            return new Size(Words.DesiredSize.Width + buttons.Width, Math.Max(Words.DesiredSize.Height, buttons.Height));
        }

        protected override Size ArrangeOverride(Size finalSize)
        {
            var buttons = Math.Min(finalSize.Width, Buttons?.DesiredSize.Width ?? 0);
            Words?.Arrange(new Rect(0, 0, finalSize.Width - buttons, finalSize.Height));
            Buttons?.Arrange(new Rect(finalSize.Width - buttons, 0, buttons, finalSize.Height));
            return finalSize;
        }
    }
}
