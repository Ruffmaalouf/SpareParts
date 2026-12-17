namespace SpareParts.Domain.Cars
{
    public sealed class UsedCarCatalogGroupDto
    {
        public string GroupCode { get; set; } = string.Empty;
        public string GroupName { get; set; } = string.Empty;
        public int PartLines { get; set; }
        public int Diagrams { get; set; }
    }
}
