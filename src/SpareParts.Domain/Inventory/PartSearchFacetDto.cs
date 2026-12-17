namespace SpareParts.Domain.Inventory
{
    /// <summary>A brand or category that has matching parts, with how many.</summary>
    public sealed class PartSearchFacetDto
    {
        public int? Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public int Count { get; set; }
    }
}
