using System.Windows.Media;

namespace SpareParts.Desktop.Wpf.ViewModels
{
    /// <summary>One segment of a stacked share bar (parts per group, or part numbers per make).</summary>
    public sealed class PartsCatalogShareSegment
    {
        public const double BarWidth = 390d;

        public PartsCatalogShareSegment(string label, int value, int total, Brush brush, bool showInLegend)
        {
            Label = label;
            CountText = PartsCatalogText.Count(value);
            Width = total > 0 ? BarWidth * value / total : 0d;
            Brush = brush;
            ShowInLegend = showInLegend;
            ToolTip = $"{label} · {CountText}";
        }

        public string Label { get; }
        public string CountText { get; }
        public double Width { get; }
        public Brush Brush { get; }
        public bool ShowInLegend { get; }
        public string ToolTip { get; }
    }
}
