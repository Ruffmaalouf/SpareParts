namespace SpareParts.Domain.Cars
{
    /// <summary>Cars that have a parts catalog loaded, plus how many used cars exist in total.</summary>
    public sealed class UsedCarCatalogOverviewDto
    {
        public int TotalCars { get; set; }
        public IReadOnlyList<UsedCarCatalogCarDto> Cars { get; set; } = [];
    }
}
