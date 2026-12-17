namespace SpareParts.Desktop.Wpf.ViewModels
{
    /// <summary>One bar in the search facets ("lines by car" / "lines by group").</summary>
    public sealed class PartsCatalogFacetRow
    {
        public const double BarMaxWidth = 196d;

        public PartsCatalogFacetRow(string label, string subLabel, int lines, int maxLines, int? usedCarId, bool isActive)
        {
            Label = label;
            SubLabel = subLabel;
            CountText = PartsCatalogText.Count(lines);
            BarWidth = maxLines > 0 ? BarMaxWidth * lines / maxLines : 0d;
            UsedCarId = usedCarId;
            IsActive = isActive;
        }

        public string Label { get; }
        public string SubLabel { get; }
        public string CountText { get; }
        public double BarWidth { get; }
        public int? UsedCarId { get; }
        public bool IsActive { get; }
    }
}
