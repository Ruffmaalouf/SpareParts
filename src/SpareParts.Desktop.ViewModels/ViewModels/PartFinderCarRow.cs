namespace SpareParts.Desktop.Wpf.ViewModels
{
    /// <summary>One owned car the part search can be narrowed to.</summary>
    public sealed class PartFinderCarRow
    {
        public int UsedCarId { get; init; }
        public int CarModelId { get; init; }
        public string Name { get; init; } = string.Empty;
        public string YearText { get; init; } = string.Empty;
    }
}
