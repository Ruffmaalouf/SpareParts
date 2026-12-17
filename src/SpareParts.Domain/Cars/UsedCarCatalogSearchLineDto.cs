namespace SpareParts.Domain.Cars
{
    public sealed class UsedCarCatalogSearchLineDto
    {
        public int UsedCarId { get; set; }
        public string Brand { get; set; } = string.Empty;
        public string Model { get; set; } = string.Empty;
        public int ModelYear { get; set; }
        public string? GroupCode { get; set; }
        public string? GroupName { get; set; }
        public string? DiagramCode { get; set; }
        public string? DiagramName { get; set; }
        public string? Position { get; set; }
        public string? PartName { get; set; }
        public string PartNumber { get; set; } = string.Empty;
        public string? Quantity { get; set; }
        public string? Comment { get; set; }
        public string? DiagramImageUrl { get; set; }
    }
}
