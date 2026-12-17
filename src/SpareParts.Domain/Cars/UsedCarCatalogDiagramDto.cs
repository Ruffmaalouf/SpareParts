namespace SpareParts.Domain.Cars
{
    public sealed class UsedCarCatalogDiagramDto
    {
        public string DiagramCode { get; set; } = string.Empty;
        public string DiagramName { get; set; } = string.Empty;
        public int PartLines { get; set; }
        public string? DiagramImageUrl { get; set; }
    }
}
