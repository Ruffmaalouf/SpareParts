namespace SpareParts.Domain.Inventory
{
    /// <summary>A part category with the asking value of its parts.</summary>
    public sealed class PartCategoryValueDto
    {
        public string Name { get; set; } = string.Empty;
        public decimal Value { get; set; }
    }
}
