using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace SpareParts.Desktop.Wpf
{
    /// <summary>Tiles of one width, as many in a row as fit, stretched so that every row is full.</summary>
    public sealed class TileFlowPanel : Panel
    {
        public static readonly DependencyProperty SmallestProperty = DependencyProperty.Register(
            nameof(Smallest), typeof(double), typeof(TileFlowPanel), new FrameworkPropertyMetadata(220d, FrameworkPropertyMetadataOptions.AffectsMeasure));

        public static readonly DependencyProperty GapProperty = DependencyProperty.Register(
            nameof(Gap), typeof(double), typeof(TileFlowPanel), new FrameworkPropertyMetadata(10d, FrameworkPropertyMetadataOptions.AffectsMeasure));

        /// <summary>The narrowest a tile may become before a row holds one less.</summary>
        public double Smallest { get => (double)GetValue(SmallestProperty); set => SetValue(SmallestProperty, value); }

        public double Gap { get => (double)GetValue(GapProperty); set => SetValue(GapProperty, value); }

        protected override Size MeasureOverride(Size availableSize)
        {
            var width = double.IsInfinity(availableSize.Width) ? InternalChildren.Count * (Smallest + Gap) : availableSize.Width;
            var columns = Columns(width);
            var tile = TileWidth(width, columns);
            foreach (UIElement child in InternalChildren)
            {
                child.Measure(new Size(tile, double.PositiveInfinity));
            }

            var rows = Enumerable.Range(0, Rows(columns)).Select(row => RowHeight(row, columns)).ToList();
            return new Size(width, rows.Sum() + (Math.Max(0, rows.Count - 1) * Gap));
        }

        protected override Size ArrangeOverride(Size finalSize)
        {
            var columns = Columns(finalSize.Width);
            var tile = TileWidth(finalSize.Width, columns);
            var top = 0d;
            for (var row = 0; row < Rows(columns); row++)
            {
                var height = RowHeight(row, columns);
                for (var index = row * columns; index < Math.Min(InternalChildren.Count, (row + 1) * columns); index++)
                {
                    InternalChildren[index].Arrange(new Rect((index % columns) * (tile + Gap), top, tile, height));
                }

                top += height + Gap;
            }

            return finalSize;
        }

        private int Columns(double width) => Math.Max(1, Math.Min(Math.Max(1, InternalChildren.Count), (int)((width + Gap) / (Smallest + Gap))));

        private double TileWidth(double width, int columns) => Math.Max(0, (width - ((columns - 1) * Gap)) / columns);

        private int Rows(int columns) => (InternalChildren.Count + columns - 1) / columns;

        private double RowHeight(int row, int columns)
            => InternalChildren.Cast<UIElement>().Skip(row * columns).Take(columns).Select(child => child.DesiredSize.Height).DefaultIfEmpty(0).Max();
    }
}
