namespace SpareParts.Infrastructure.Services;

/// <summary>The columns of a PartDto, for queries on dbo.Parts p joined with <see cref="StockJoin"/>.</summary>
internal static class PartListSql
{
    public const string Columns =
        """
    p.Id,
    p.InternalCode,
    p.Barcode,
    p.Name,
    p.OEMNumber,
    p.Condition,
    p.CategoryId,
    p.BrandId,
    p.CostPrice,
    p.SalePrice,
    p.AveragePrice,
    p.EstimatedMarketPrice,
    p.CostAllocationPercent,
    p.AllocatedCost,
    p.MinimumSellPrice,
    p.FastSalePrice,
    p.WholesalePrice,
    p.RecommendedPrice,
    p.PricingStatus,
    p.PricingCalculatedAt,
    p.Currency,
    p.MinStock,
    StockQuantity = ISNULL(stock.Quantity, 0),
    ReservedQuantity = ISNULL(stock.ReservedQuantity, 0),
    AvailableQuantity = ISNULL(stock.Quantity - stock.ReservedQuantity, 0),
    p.ImageUrls,
    ImageUrl = CASE WHEN ISJSON(p.ImageUrls) = 1 THEN JSON_VALUE(p.ImageUrls, '$[0]') ELSE NULL END,
    p.Notes,
    p.UsedCarId,
    p.IsActive
""";

    public const string StockJoin =
        """
LEFT JOIN
(
    SELECT s.PartId,
           Quantity = SUM(ISNULL(s.Quantity, 0)),
           ReservedQuantity = SUM(ISNULL(s.ReservedQuantity, 0))
    FROM dbo.Stock s
    GROUP BY s.PartId
) stock ON stock.PartId = p.Id
""";
}
