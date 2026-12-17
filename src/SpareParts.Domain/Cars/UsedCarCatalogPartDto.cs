namespace SpareParts.Domain.Cars
{
    public sealed class UsedCarCatalogPartDto
    {
        public int Id { get; set; }
        public string? Position { get; set; }
        public string? PartName { get; set; }
        public string PartNumber { get; set; } = string.Empty;
        public string? Quantity { get; set; }
        public string? ProductionDate { get; set; }
        public string? Comment { get; set; }
    }
}
