using System;
using System.Windows;
using System.Windows.Controls;

namespace SpareParts.Desktop.Wpf
{
    /// <summary>Lays out up to four photos of one message: one large, two side by side, or a large one above two.</summary>
    public sealed class ChatPhotoGrid : Panel
    {
        private const double Gap = 5;
        private const double SmallWidth = 190;
        private const double SmallHeight = 154;
        private const double WideHeight = 200;
        private const double StickerSide = 140;
        private static readonly Size Single = new(290, 218);

        public static readonly DependencyProperty IsStickerProperty = DependencyProperty.Register(
            nameof(IsSticker), typeof(bool), typeof(ChatPhotoGrid), new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.AffectsMeasure));

        public bool IsSticker { get => (bool)GetValue(IsStickerProperty); set => SetValue(IsStickerProperty, value); }

        protected override Size MeasureOverride(Size availableSize)
        {
            var width = 0d;
            var height = 0d;
            for (var index = 0; index < InternalChildren.Count; index++)
            {
                var place = PlaceOf(index, availableSize.Width);
                InternalChildren[index].Measure(place.Size);
                width = Math.Max(width, place.Right);
                height = Math.Max(height, place.Bottom);
            }

            return new Size(width, height);
        }

        protected override Size ArrangeOverride(Size finalSize)
        {
            for (var index = 0; index < InternalChildren.Count; index++)
            {
                InternalChildren[index].Arrange(PlaceOf(index, finalSize.Width));
            }

            return finalSize;
        }

        private Rect PlaceOf(int index, double available)
        {
            if (IsSticker)
            {
                return new Rect(0, 0, StickerSide, StickerSide);
            }

            if (InternalChildren.Count == 1)
            {
                return new Rect(0, 0, Math.Min(Single.Width, available), Single.Height);
            }

            var width = Math.Max(0, Math.Min(SmallWidth, (available - Gap) / 2));
            if (InternalChildren.Count == 3)
            {
                return index == 0
                    ? new Rect(0, 0, (width * 2) + Gap, WideHeight)
                    : new Rect((index - 1) * (width + Gap), WideHeight + Gap, width, SmallHeight);
            }

            return new Rect(index % 2 * (width + Gap), index / 2 * (SmallHeight + Gap), width, SmallHeight);
        }
    }
}
