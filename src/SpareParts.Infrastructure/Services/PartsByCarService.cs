using Dapper;
using SpareParts.Domain.Inventory;
using SpareParts.Infrastructure.Interfaces;

namespace SpareParts.Infrastructure.Services;

/// <summary>Counts the linked parts of every donor car and picks the few worth selling first.</summary>
public sealed class PartsByCarService
{
    private const int TopPartsPerCar = 5;

    private readonly ISqlConnectionFactory _factory;
    private readonly ITenantContext _tenantContext;

    public PartsByCarService(ISqlConnectionFactory factory, ITenantContext tenantContext)
    {
        _factory = factory;
        _tenantContext = tenantContext;
    }

    // The score is the one the used-cars screens rank with: expected sale plus 60% of the expected margin.
    public PartsByCarDto Get()
    {
        using var connection = _factory.CreateConnection();
        using var results = connection.QueryMultiple(
            $"""
SET NOCOUNT ON;

SELECT p.UsedCarId, PartCount = COUNT(*)
FROM dbo.Parts p
WHERE p.IsActive = 1
  AND p.UsedCarId IS NOT NULL
  AND (@TenantId = 0 OR p.TenantId = @TenantId)
GROUP BY p.UsedCarId;

SELECT ranked.Id, ranked.Position
INTO #top
FROM
(
    SELECT p.Id,
           Position = ROW_NUMBER() OVER (
               PARTITION BY p.UsedCarId
               ORDER BY value.Sale * value.Quantity + 0.6 * CASE WHEN value.Sale > value.Cost THEN (value.Sale - value.Cost) * value.Quantity ELSE 0 END DESC,
                        (value.Sale - value.Cost) * value.Quantity DESC,
                        p.Name,
                        p.Id)
    FROM dbo.Parts p
    {PartListSql.StockJoin}
    CROSS APPLY
    (
        SELECT Sale = COALESCE(NULLIF(p.RecommendedPrice, 0), NULLIF(p.SalePrice, 0), NULLIF(p.EstimatedMarketPrice, 0), p.AveragePrice, 0),
               Cost = COALESCE(NULLIF(p.MinimumSellPrice, 0), NULLIF(p.AllocatedCost, 0), NULLIF(p.CostPrice, 0), p.AveragePrice, 0),
               Quantity = CASE WHEN stock.ReservedQuantity < 0 THEN stock.Quantity - stock.ReservedQuantity ELSE stock.Quantity END
    ) value
    WHERE p.IsActive = 1
      AND (@TenantId = 0 OR p.TenantId = @TenantId)
      AND value.Quantity > 0
      AND (value.Sale > 0 OR value.Cost > 0)
) ranked
WHERE ranked.Position <= @Take;

SELECT {PartListSql.Columns}
FROM #top t
INNER JOIN dbo.Parts p ON p.Id = t.Id
{PartListSql.StockJoin}
ORDER BY p.UsedCarId, t.Position;
""",
            new { _tenantContext.TenantId, Take = TopPartsPerCar });

        var counts = results.Read<CarPartCount>().ToList();
        var topParts = results.Read<PartDto>().ToLookup(part => part.UsedCarId);

        return new PartsByCarDto
        {
            Cars = counts
                .Select(car => new CarPartsDto
                {
                    UsedCarId = car.UsedCarId,
                    PartCount = car.PartCount,
                    TopParts = topParts[car.UsedCarId].ToArray()
                })
                .ToArray(),
            UnassignedTopParts = topParts[null].ToArray()
        };
    }
}
