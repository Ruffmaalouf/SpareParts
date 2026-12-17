namespace SpareParts.Domain.Cars
{
    public sealed class UsedCarCatalogCarDto
    {
        public int UsedCarId { get; set; }
        public string Brand { get; set; } = string.Empty;
        public string Model { get; set; } = string.Empty;
        public int ModelYear { get; set; }
        public string? VinNumber { get; set; }
        public string? CatalogModel { get; set; }
        public int PartLines { get; set; }
        public int PartNumbers { get; set; }
        public int Diagrams { get; set; }
        public int Groups { get; set; }
    }
}
