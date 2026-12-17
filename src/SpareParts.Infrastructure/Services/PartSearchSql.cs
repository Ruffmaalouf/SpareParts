using SpareParts.Domain.Inventory;

namespace SpareParts.Infrastructure.Services;

/// <summary>The SQL pieces of the part search. They all work on #matches, one row per matching part.</summary>
internal static class PartSearchSql
{
    public const string ItemColumns =
        """
    p.Id,
    p.InternalCode,
    p.Barcode,
    p.Name,
    m.ShortName,
    p.OEMNumber,
    p.UsedCarId,
    m.CarName,
    m.BrandName,
    p.BrandId,
    p.CategoryId,
    CategoryName = ISNULL(c.Name, N''),
    p.Condition,
    p.Notes,
    m.StockQuantity,
    m.ReservedQuantity,
    AvailableQuantity = m.StockQuantity - m.ReservedQuantity,
    p.MinStock,
    p.SalePrice,
    p.CostPrice,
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
    Currency = ISNULL(NULLIF(p.Currency, N''), N'USD'),
    p.ImageUrls,
    ImageUrl = CASE WHEN ISJSON(p.ImageUrls) = 1 THEN JSON_VALUE(p.ImageUrls, '$[0]') ELSE NULL END,
    p.IsActive,
    m.DemandCount
""";

    public const string LowMargin =
        """
(m.SalePrice <= 0
    OR (m.CostPrice > 0 AND (m.SalePrice - m.CostPrice) / NULLIF(m.SalePrice, 0) < 0.22)
    OR (m.MarketPrice > 0 AND m.SalePrice < m.MarketPrice * 0.9))
""";

    public const string LowStock = "(m.StockQuantity - m.ReservedQuantity <= m.MinStock)";
    public const string QuoteReady = "(m.DemandCount > 0 AND m.StockQuantity - m.ReservedQuantity > 0)";
    public const string SourceNeeded = "(m.DemandCount > 0 AND m.StockQuantity - m.ReservedQuantity <= 0 AND m.ReservedQuantity <= 0)";
    public const string SoldOut = "(m.StockQuantity - m.ReservedQuantity <= 0 AND m.ReservedQuantity <= 0)";

    /// <summary>The open customer requests. Runs before the matches, which need to know whether one is about the typed text.</summary>
    public const string Requests =
        """
SET NOCOUNT ON;

SELECT r.Id,
       r.PartId,
       Number = NULLIF(UPPER(REPLACE(REPLACE(REPLACE(ISNULL(r.RequestedOemNumber, N''), N'-', N''), N' ', N''), N'.', N'')), N'') COLLATE Latin1_General_100_BIN2,
       IsTextHit = CASE
           WHEN @Text <> N'' AND CHARINDEX(@Text, UPPER(CONCAT(r.CustomerName, N' ', r.CustomerPhone, N' ', r.RequestedPartName, N' ', r.RequestedOemNumber, N' ', r.VehicleDetails, N' ', r.Notes))) > 0 THEN 1
           ELSE 0
       END
INTO #requests
FROM dbo.PartRequests r
WHERE r.Status IN (N'Open', N'Contacted', N'Reserved')
  AND (@TenantId = 0 OR r.TenantId = @TenantId);

DECLARE @HasRequestHit BIT = CASE WHEN EXISTS (SELECT 1 FROM #requests WHERE IsTextHit = 1) THEN 1 ELSE 0 END;
""";

    // A request linked to a part matches only that part, one with a part number matches by number.
    // Any other request matches when the part has all its words, at least one of them in the part's
    // own name. With tens of thousands of parts a looser match marks hundreds of them as wanted.
    private const string Demand =
        """
SELECT DISTINCT r.Id, Word = UPPER(word.value) COLLATE Latin1_General_100_BIN2
INTO #requestWords
FROM dbo.PartRequests r
INNER JOIN #requests active ON active.Id = r.Id AND active.PartId IS NULL AND LEN(ISNULL(active.Number, N'')) < 4
CROSS APPLY STRING_SPLIT(TRANSLATE(ISNULL(r.RequestedPartName, N''), N',.;:/()-', N'        '), N' ') word
WHERE LEN(word.value) >= 3;

SELECT DISTINCT found.PartId, found.RequestId
INTO #demand
FROM
(
    SELECT PartId = m.Id, RequestId = r.Id
    FROM #matches m
    INNER JOIN #requests r ON r.PartId = m.Id
    UNION ALL
    SELECT m.Id, r.Id
    FROM #matches m
    INNER JOIN #requests r
        ON r.PartId IS NULL
       AND LEN(r.Number) >= 4
       AND LEN(m.Number) >= 4
       AND (CHARINDEX(r.Number, m.Number) > 0 OR CHARINDEX(m.Number, r.Number) > 0)
    UNION ALL
    SELECT m.Id, w.Id
    FROM #matches m
    INNER JOIN #requestWords w ON CHARINDEX(w.Word, m.Haystack) > 0
    INNER JOIN (SELECT Id, Words = COUNT(*) FROM #requestWords GROUP BY Id) total ON total.Id = w.Id
    GROUP BY m.Id, w.Id, total.Words
    HAVING COUNT(*) = total.Words
       AND MAX(CASE WHEN CHARINDEX(w.Word, UPPER(m.ShortName) COLLATE Latin1_General_100_BIN2) > 0 THEN 1 ELSE 0 END) = 1
) found;

UPDATE m
SET DemandCount = demand.Requests
FROM #matches m
INNER JOIN (SELECT PartId, Requests = COUNT(*) FROM #demand GROUP BY PartId) demand ON demand.PartId = m.Id;
""";

    private const string DropUnwantedTextMisses =
        """
DELETE m
FROM #matches m
WHERE m.IsTextHit = 0
  AND NOT EXISTS
  (
      SELECT 1
      FROM #demand d
      INNER JOIN #requests r ON r.Id = d.RequestId AND r.IsTextHit = 1
      WHERE d.PartId = m.Id
  );
""";

    /// <summary>Fills DemandCount and #demand from #requests. A wide text search also keeps parts found through a customer request.</summary>
    public static string BuildDemand(bool keepRequestHits)
        => keepRequestHits ? string.Join(Environment.NewLine, Demand, DropUnwantedTextMisses) : Demand;

    // Upper-cased binary comparison is about twice as fast as the database's Arabic collation here.
    public static string BuildMatches(PartSearchRequest request, PartSearchText text, bool keepRequestHits, bool needsDamaged)
    {
        var textHit = text.Words.Count == 0
            ? "1 = 1"
            : $"""
(({string.Join(" AND ", text.Words.Select((_, index) => $"CHARINDEX(@Word{index}, hay.Haystack) > 0"))})
       OR (@Number IS NOT NULL AND CHARINDEX(@Number, number.Number) > 0))
""";
        var needsPlace = request.Wide || !string.IsNullOrWhiteSpace(request.Location);
        var placeJoins = needsPlace
            ? """
LEFT JOIN dbo.Location loc ON loc.LocationId = uc.LocationId
LEFT JOIN dbo.Suppliers supplier ON supplier.Id = uc.SupplierId
"""
            : string.Empty;
        const string place = "COALESCE(NULLIF(LTRIM(RTRIM(loc.Name)), N''), uc.Location)";
        var wideText = request.Wide
            ? $", N' ', p.Notes, N' ', {place}, N' ', supplier.Name, CASE WHEN uc.Id IS NULL THEN N'' ELSE CONCAT(N' donor ', uc.Id) END"
            : string.Empty;

        return
            $"""
SET NOCOUNT ON;

SELECT p.Id,
       p.InternalCode,
       p.CategoryId,
       p.UsedCarId,
       car.BrandName,
       car.CarName,
       short.ShortName,
       hay.Haystack,
       number.Number,
       StockQuantity = ISNULL(stock.Quantity, 0),
       ReservedQuantity = ISNULL(stock.ReservedQuantity, 0),
       p.MinStock,
       p.SalePrice,
       p.CostPrice,
       MarketPrice = COALESCE(NULLIF(p.EstimatedMarketPrice, 0), p.AveragePrice, 0),
       DemandCount = 0,
       IsDamaged = {(needsDamaged ? "CASE WHEN CHARINDEX(N'DAMAGED', UPPER(CONCAT(p.Name, N' ', p.Notes)) COLLATE Latin1_General_100_BIN2) > 0 THEN 1 ELSE 0 END" : "0")},
       IsTextHit = {(keepRequestHits ? $"CASE WHEN {textHit} THEN 1 ELSE 0 END" : "1")},
       MatchRank = CASE
           WHEN @Text = N'' THEN 1
           WHEN number.Number = @Number OR UPPER(p.InternalCode) = @Text OR UPPER(p.Barcode) = @Text THEN 0
           WHEN UPPER(short.ShortName) = @Text THEN 1
           WHEN LEFT(UPPER(short.ShortName), LEN(@Text)) = @Text THEN 2
           WHEN CHARINDEX(@Text, UPPER(short.ShortName)) > 0 THEN 3
           ELSE 4
       END
INTO #matches
FROM dbo.Parts p
LEFT JOIN
(
    SELECT s.PartId,
           Quantity = SUM(ISNULL(s.Quantity, 0)),
           ReservedQuantity = SUM(ISNULL(s.ReservedQuantity, 0))
    FROM dbo.Stock s
    WHERE (@WarehouseId IS NULL OR s.WarehouseId = @WarehouseId)
    GROUP BY s.PartId
) stock ON stock.PartId = p.Id
LEFT JOIN dbo.UsedCars uc ON uc.Id = p.UsedCarId
LEFT JOIN dbo.CarModels cm ON cm.Id = uc.CarModelId
LEFT JOIN dbo.CarBrands cb ON cb.Id = cm.CarBrandId
{placeJoins}
CROSS APPLY
(
    SELECT BrandName = ISNULL(cb.Name, N''),
           CarName = CASE WHEN uc.Id IS NULL THEN N'' ELSE LTRIM(RTRIM(CONCAT(uc.ModelYear, N' ', cb.Name, N' ', cm.Name))) END
) car
CROSS APPLY
(
    SELECT ShortName = CASE
        WHEN car.CarName <> N'' AND LEN(p.Name) > LEN(car.CarName) + 1 AND LEFT(p.Name, LEN(car.CarName) + 1) = car.CarName + N' '
            THEN SUBSTRING(p.Name, LEN(car.CarName) + 2, 200)
        ELSE p.Name
    END
) short
CROSS APPLY
(
    SELECT Haystack = UPPER(CONCAT(car.CarName, N' ', p.Name, N' ', p.OEMNumber, N' ', p.InternalCode, N' ', p.Barcode{wideText}) COLLATE Latin1_General_100_BIN2)
) hay
CROSS APPLY
(
    SELECT Number = UPPER(REPLACE(REPLACE(REPLACE(ISNULL(p.OEMNumber, N'') COLLATE Latin1_General_100_BIN2, N'-', N''), N' ', N''), N'.', N''))
) number
WHERE p.IsActive = 1
  AND (@TenantId = 0 OR p.TenantId = @TenantId)
  AND (@PartId IS NULL OR p.Id = @PartId)
  {(request.Ids is { Length: > 0 } ? "AND p.Id IN @Ids" : string.Empty)}
  AND (@UsedCarId IS NULL OR p.UsedCarId = @UsedCarId)
  AND (@Unassigned = 0 OR p.UsedCarId IS NULL)
  AND (@Condition IS NULL OR p.Condition = @Condition)
  AND (@InStock = 0 OR ISNULL(stock.Quantity - stock.ReservedQuantity, 0) > 0)
  AND (@WithPrice = 0 OR p.SalePrice > 0)
  AND (@MinPrice IS NULL OR p.SalePrice >= @MinPrice)
  AND (@MaxPrice IS NULL OR p.SalePrice <= @MaxPrice)
  {(string.IsNullOrWhiteSpace(request.Location) ? string.Empty : $"AND CHARINDEX(@Location, {place}) > 0")}
  AND ({textHit}{(keepRequestHits ? " OR @HasRequestHit = 1" : string.Empty)})
OPTION (RECOMPILE);
""";
    }

    public static string BuildStatusFilter(string? status)
    {
        var keep = status switch
        {
            PartSearchStatus.Available => "m.StockQuantity - m.ReservedQuantity > 0",
            PartSearchStatus.Reserved => "m.ReservedQuantity > 0",
            PartSearchStatus.Sold => SoldOut,
            PartSearchStatus.LowStock => LowStock,
            PartSearchStatus.Demand => "m.DemandCount > 0",
            PartSearchStatus.Action => $"m.DemandCount > 0 OR {LowStock} OR {LowMargin}",
            PartSearchStatus.Damaged => "m.IsDamaged = 1",
            PartSearchStatus.Donor => "m.UsedCarId IS NOT NULL",
            PartSearchStatus.QuoteReady => QuoteReady,
            PartSearchStatus.SourceNeeded => SourceNeeded,
            PartSearchStatus.MarginWatch => LowMargin,
            _ => null
        };

        return keep is null ? string.Empty : $"DELETE m FROM #matches m WHERE NOT ({keep});";
    }

    /// <summary>An exact part number, code or barcode always comes first, whatever the sort.</summary>
    public static string BuildOrder(string? sort)
    {
        var order = sort switch
        {
            PartSearchSort.Code => "m.InternalCode, m.Id",
            PartSearchSort.LowStock => $"CASE WHEN {LowStock} THEN 0 ELSE 1 END, m.InternalCode, m.Id",
            PartSearchSort.Quantity => "CASE WHEN m.UsedCarId IS NULL THEN 1 ELSE 0 END, m.StockQuantity - m.ReservedQuantity DESC, m.Id",
            PartSearchSort.Pricing =>
                """
CASE WHEN m.SalePrice > 0 THEN 1 ELSE 0 END,
         m.DemandCount DESC,
         CASE WHEN m.MarketPrice > m.SalePrice AND m.MarketPrice > m.CostPrice / 0.72 THEN m.MarketPrice
              WHEN m.CostPrice / 0.72 > m.SalePrice THEN m.CostPrice / 0.72
              ELSE m.SalePrice END DESC,
         m.Id
""",
            PartSearchSort.Urgent =>
                $"""
CASE WHEN {SourceNeeded} THEN 24 ELSE 0 END
           + CASE WHEN {QuoteReady} THEN 18 ELSE 0 END
           + CASE WHEN m.IsDamaged = 1 THEN 14 ELSE 0 END
           + CASE WHEN {LowStock} THEN 10 ELSE 0 END
           + CASE WHEN {LowMargin} THEN 8 ELSE 0 END
           + m.DemandCount * 5 DESC,
         m.ShortName,
         m.Id
""",
            _ =>
                """
CASE WHEN m.StockQuantity - m.ReservedQuantity > 0 THEN 0 ELSE 1 END,
         m.MatchRank,
         CASE WHEN @Text = N'' THEN CASE WHEN m.ShortName LIKE N'[A-Z]%' THEN 0 ELSE 1 END ELSE LEN(m.ShortName) END,
         m.ShortName,
         m.CarName,
         m.Id
"""
        };

        return $"CASE WHEN m.MatchRank = 0 THEN 0 ELSE 1 END, {order}";
    }
}
