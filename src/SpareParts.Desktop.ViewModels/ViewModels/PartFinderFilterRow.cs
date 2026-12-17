namespace SpareParts.Desktop.Wpf.ViewModels
{
    /// <summary>A brand or category the part search can be narrowed to, with how many parts it has.</summary>
    public sealed class PartFinderFilterRow
    {
        public int? Id { get; init; }
        public string Name { get; init; } = string.Empty;
        public string Label { get; init; } = string.Empty;
        public string CountText { get; init; } = string.Empty;
        public bool IsSelected { get; init; }
    }
}
