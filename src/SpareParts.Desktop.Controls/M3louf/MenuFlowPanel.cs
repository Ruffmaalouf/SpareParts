using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace SpareParts.Desktop.Wpf
{
    /// <summary>
    /// Lays out the groups of the "All screens" menu. Every tile has the same width across the page, and short groups share a row
    /// while their tiles fit next to each other.
    /// </summary>
    public sealed class MenuFlowPanel : Panel
    {
        private const double SmallestTile = 218;
        private const double TileGap = 9;

        public static readonly DependencyProperty TilesProperty = DependencyProperty.RegisterAttached(
            "Tiles", typeof(int), typeof(MenuFlowPanel), new FrameworkPropertyMetadata(1, FrameworkPropertyMetadataOptions.AffectsParentMeasure));

        private static readonly DependencyPropertyKey TileWidthPropertyKey = DependencyProperty.RegisterReadOnly(
            nameof(TileWidth), typeof(double), typeof(MenuFlowPanel), new PropertyMetadata(SmallestTile + TileGap));

        public static readonly DependencyProperty TileWidthProperty = TileWidthPropertyKey.DependencyProperty;

        /// <summary>Width of one tile with the gap behind it; the groups lay out their own tiles with it.</summary>
        public double TileWidth => (double)GetValue(TileWidthProperty);

        /// <summary>How many tiles the group holds.</summary>
        public static int GetTiles(DependencyObject element) => (int)element.GetValue(TilesProperty);

        public static void SetTiles(DependencyObject element, int value) => element.SetValue(TilesProperty, value);

        protected override Size MeasureOverride(Size availableSize)
        {
            var width = double.IsInfinity(availableSize.Width) ? 1200 : availableSize.Width;
            SetValue(TileWidthPropertyKey, Math.Floor(width / Columns(width)));
            return new Size(width, Flow(width, (child, place) => child.Measure(new Size(place.Width, double.PositiveInfinity))));
        }

        protected override Size ArrangeOverride(Size finalSize)
        {
            Flow(finalSize.Width, (child, place) => child.Arrange(place));
            return finalSize;
        }

        private static int Columns(double width) => Math.Max(1, (int)(width / (SmallestTile + TileGap)));

        // Walks through the groups in order and returns the height they take together.
        private double Flow(double width, Action<UIElement, Rect> place)
        {
            var columns = Columns(width);
            var children = InternalChildren.Cast<UIElement>().ToList();
            var top = 0d;
            for (var index = 0; index < children.Count;)
            {
                var first = index;
                var used = 0;
                while (index < children.Count && (index == first || used + GetTiles(children[index]) <= columns))
                {
                    used += GetTiles(children[index++]);
                }

                var left = 0d;
                var height = 0d;
                for (var item = first; item < index; item++)
                {
                    var room = item == index - 1 ? width - left : GetTiles(children[item]) * TileWidth;
                    place(children[item], new Rect(left, top, Math.Max(0, room), children[item].DesiredSize.Height));
                    height = Math.Max(height, children[item].DesiredSize.Height);
                    left += room;
                }

                top += height;
            }

            return top;
        }
    }
}
