namespace SpareParts.Infrastructure.Services;

internal sealed class PartSearchSale
{
    public int PartId { get; set; }
    public string? TransactionNumber { get; set; }
    public decimal UnitPrice { get; set; }
    public string? CurrencyCode { get; set; }
}
