namespace SpareParts.Domain.Cars
{
    /// <summary>Catalog lines matching a search. <see cref="Lines"/> is capped; <see cref="TotalLines"/> is the full count.</summary>
    public sealed class UsedCarCatalogSearchResultDto
    {
        public string Query { get; set; } = string.Empty;
        public int TotalLines { get; set; }
        public IReadOnlyList<UsedCarCatalogSearchLineDto> Lines { get; set; } = [];
    }
}
