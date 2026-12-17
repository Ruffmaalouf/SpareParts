namespace SpareParts.Infrastructure.Services;

internal sealed class UsedCarTwinPartRow
{
    public int PartId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string InternalCode { get; set; } = string.Empty;
    public string? OemNumber { get; set; }
    public int? CategoryId { get; set; }
    public string CategoryName { get; set; } = string.Empty;
    public int Condition { get; set; }
    public DateTime ListedAt { get; set; }
    public decimal RemainingQuantity { get; set; }
    public decimal ReservedQuantity { get; set; }
    public decimal AvailableQuantity { get; set; }
    public decimal SalePrice { get; set; }
    public decimal MarketValue { get; set; }
    public string Currency { get; set; } = "USD";
    public string? ImageUrl { get; set; }
    public string? StorageLocation { get; set; }
    public DateTime? SoldAt { get; set; }
    public decimal? SoldAmountBase { get; set; }
}
