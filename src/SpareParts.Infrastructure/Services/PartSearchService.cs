using Dapper;
using SpareParts.Domain.Inventory;
using SpareParts.Domain.Transactions;
using SpareParts.Infrastructure.Interfaces;

namespace SpareParts.Infrastructure.Services;

/// <summary>
/// Finds parts by name, part number, code or barcode and returns one page at a time, so the sale and
/// parts screens stay fast however many parts the store has.
/// </summary>
public sealed class PartSearchService
{
    private const int FocusSize = 4;
    private const int MostInStockSize = 5;
    private const int MaxMostInStockSize = 20;
    private const int TopCategoriesSize = 6;

    private readonly ISqlConnectionFactory _factory;
    private readonly ITenantContext _tenantContext;

    public PartSearchService(ISqlConnectionFactory factory, ITenantContext tenantContext)
    {
        _factory = factory;
        _tenantContext = tenantContext;
    }

    public PartSearchResultDto Search(PartSearchRequest request)
    {
        var text = PartSearchText.Parse(request.Q);
        var status = PartSearchStatus.Normalize(request.Status);
        var page = Math.Max(1, request.Page);
        var pageSize = Math.Clamp(request.PageSize, 1, PartSearchRequest.MaxPageSize);
        var sort = PartSearchSort.Normalize(request.Sort);
        var parameters = BuildParameters(request, text);
        parameters.Add("Offset", (page - 1) * pageSize);
        parameters.Add("PageSize", pageSize);

        var keepRequestHits = request.Wide && text.Words.Count > 0;
        var needsDamaged = status == PartSearchStatus.Damaged || sort == PartSearchSort.Urgent;
        var needsDemand = request.WithDemand
            || keepRequestHits
            || sort is PartSearchSort.Pricing or PartSearchSort.Urgent
            || status is PartSearchStatus.Demand or PartSearchStatus.Action or PartSearchStatus.QuoteReady or PartSearchStatus.SourceNeeded;
        var sql =
            $"""
{(needsDemand ? PartSearchSql.Requests : string.Empty)}
{PartSearchSql.BuildMatches(request, text, keepRequestHits, needsDamaged)}
{(needsDemand ? PartSearchSql.BuildDemand(keepRequestHits) : string.Empty)}
{PartSearchSql.BuildStatusFilter(status)}

SELECT COUNT(*) FROM #matches;

SELECT Name = m.BrandName, [Count] = COUNT(*)
FROM #matches m
GROUP BY m.BrandName
ORDER BY COUNT(*) DESC, m.BrandName;

SELECT Id = m.CategoryId, Name = ISNULL(c.Name, N''), [Count] = COUNT(*)
FROM #matches m
LEFT JOIN dbo.Categories c ON c.Id = m.CategoryId
WHERE (@Brand IS NULL OR m.BrandName = @Brand)
GROUP BY m.CategoryId, c.Name
ORDER BY COUNT(*) DESC, c.Name;

DELETE m
FROM #matches m
WHERE (@Brand IS NOT NULL AND m.BrandName <> @Brand)
   OR (@CategoryId IS NOT NULL AND m.CategoryId <> @CategoryId);

SELECT COUNT(*) FROM #matches;

-- The page is picked first: sorting every match with its notes and pictures takes far more memory.
SELECT m.Id, Position = ROW_NUMBER() OVER (ORDER BY {PartSearchSql.BuildOrder(sort)})
INTO #page
FROM #matches m
ORDER BY Position
OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY;

SELECT {PartSearchSql.ItemColumns}
FROM #page
INNER JOIN #matches m ON m.Id = #page.Id
INNER JOIN dbo.Parts p ON p.Id = m.Id
LEFT JOIN dbo.Categories c ON c.Id = p.CategoryId
ORDER BY #page.Position;
{(needsDemand ? "SELECT d.PartId, d.RequestId FROM #demand d INNER JOIN #matches m ON m.Id = d.PartId;" : string.Empty)}
""";

        using var connection = _factory.CreateConnection();
        using var results = connection.QueryMultiple(sql, parameters);
        var allCount = results.ReadFirst<int>();
        var brands = results.Read<PartSearchFacetDto>().ToList();
        var categories = results.Read<PartSearchFacetDto>().ToList();
        var totalCount = results.ReadFirst<int>();
        var items = results.Read<PartSearchItemDto>().ToList();
        var demand = needsDemand ? results.Read<PartSearchDemand>().ToLookup(row => row.PartId, row => row.RequestId) : null;
        results.Dispose();

        CompleteItems(connection, items);
        if (demand is not null)
        {
            foreach (var item in items.Where(item => item.DemandCount > 0))
            {
                item.RequestIds = demand[item.Id].ToArray();
            }
        }

        return new PartSearchResultDto
        {
            Page = page,
            PageSize = pageSize,
            AllCount = allCount,
            TotalCount = totalCount,
            Items = items,
            Brands = page == 1 ? brands : [],
            Categories = page == 1 ? categories : []
        };
    }

    public PartsSummaryDto GetSummary(int mostInStock = MostInStockSize)
    {
        var request = new PartSearchRequest();
        var text = PartSearchText.Parse(null);
        var parameters = BuildParameters(request, text);
        parameters.Add("Take", FocusSize);
        parameters.Add("TopTake", Math.Clamp(mostInStock, 1, MaxMostInStockSize));
        parameters.Add("TopCategories", TopCategoriesSize);

        var sql =
            $"""
{PartSearchSql.Requests}
{PartSearchSql.BuildMatches(request, text, keepRequestHits: false, needsDamaged: false)}
{PartSearchSql.BuildDemand(keepRequestHits: false)}

SELECT Total = COUNT(*),
       Available = ISNULL(SUM(CASE WHEN m.StockQuantity - m.ReservedQuantity > 0 THEN 1 ELSE 0 END), 0),
       Reserved = ISNULL(SUM(CASE WHEN m.ReservedQuantity > 0 THEN 1 ELSE 0 END), 0),
       Sold = ISNULL(SUM(CASE WHEN {PartSearchSql.SoldOut} THEN 1 ELSE 0 END), 0),
       LowStock = ISNULL(SUM(CASE WHEN {PartSearchSql.LowStock} THEN 1 ELSE 0 END), 0),
       Demand = ISNULL(SUM(CASE WHEN m.DemandCount > 0 THEN 1 ELSE 0 END), 0),
       QuoteReady = ISNULL(SUM(CASE WHEN {PartSearchSql.QuoteReady} THEN 1 ELSE 0 END), 0),
       SourceNeeded = ISNULL(SUM(CASE WHEN {PartSearchSql.SourceNeeded} THEN 1 ELSE 0 END), 0),
       MatchedRequests = (SELECT COUNT(DISTINCT RequestId) FROM #demand),
       Action = ISNULL(SUM(CASE WHEN m.DemandCount > 0 OR {PartSearchSql.LowStock} OR {PartSearchSql.LowMargin} THEN 1 ELSE 0 END), 0),
       WithoutPrice = ISNULL(SUM(CASE WHEN m.SalePrice <= 0 THEN 1 ELSE 0 END), 0),
       DonorParts = ISNULL(SUM(CASE WHEN m.CarName <> N'' THEN 1 ELSE 0 END), 0),
       MarginWatch = ISNULL(SUM(CASE WHEN {PartSearchSql.LowMargin} THEN 1 ELSE 0 END), 0)
FROM #matches m;

SELECT TOP (@Take) {PartSearchSql.ItemColumns}
FROM #matches m
INNER JOIN dbo.Parts p ON p.Id = m.Id
LEFT JOIN dbo.Categories c ON c.Id = p.CategoryId
WHERE m.DemandCount > 0 OR {PartSearchSql.LowStock} OR {PartSearchSql.LowMargin}
ORDER BY CASE
             WHEN m.DemandCount > 0 AND m.StockQuantity <= 0 THEN 30 + m.DemandCount * 5
             WHEN m.DemandCount > 0 AND m.StockQuantity - m.ReservedQuantity > 0 THEN 24 + m.DemandCount * 5
             WHEN {PartSearchSql.LowStock} THEN 14
             ELSE 10
         END DESC,
         m.ShortName,
         m.Id;

SELECT TOP (@TopTake) {PartSearchSql.ItemColumns}
FROM #matches m
INNER JOIN dbo.Parts p ON p.Id = m.Id
LEFT JOIN dbo.Categories c ON c.Id = p.CategoryId
ORDER BY m.StockQuantity - m.ReservedQuantity DESC, m.Id;

SELECT TOP (@TopCategories)
       Name = ISNULL(c.Name, N'Other'),
       Value = SUM(m.SalePrice * CASE WHEN m.StockQuantity - m.ReservedQuantity > 1 THEN m.StockQuantity - m.ReservedQuantity ELSE 1 END)
FROM #matches m
LEFT JOIN dbo.Categories c ON c.Id = m.CategoryId
GROUP BY ISNULL(c.Name, N'Other')
ORDER BY Value DESC, Name;
""";

        using var connection = _factory.CreateConnection();
        using var results = connection.QueryMultiple(sql, parameters);
        var summary = results.ReadFirst<PartsSummaryDto>();
        var focus = results.Read<PartSearchItemDto>().ToList();
        var mostInStockParts = results.Read<PartSearchItemDto>().ToList();
        summary.TopCategories = results.Read<PartCategoryValueDto>().ToList();
        results.Dispose();

        CompleteItems(connection, focus);
        CompleteItems(connection, mostInStockParts);
        summary.Focus = focus;
        summary.MostInStock = mostInStockParts;
        return summary;
    }

    private DynamicParameters BuildParameters(PartSearchRequest request, PartSearchText text)
    {
        var parameters = new DynamicParameters();
        parameters.Add("TenantId", _tenantContext.TenantId);
        parameters.Add("PartId", request.PartId);
        parameters.Add("UsedCarId", request.UsedCarId);
        parameters.Add("Unassigned", request.Unassigned);
        parameters.Add("Location", request.Location?.Trim());
        if (request.Ids is { Length: > 0 } ids)
        {
            parameters.Add("Ids", ids);
        }

        parameters.Add("WarehouseId", request.WarehouseId);
        parameters.Add("Brand", string.IsNullOrWhiteSpace(request.Brand) ? null : request.Brand.Trim());
        parameters.Add("CategoryId", request.CategoryId);
        parameters.Add("Condition", (int?)request.Condition);
        parameters.Add("InStock", request.InStock);
        parameters.Add("WithPrice", request.WithPrice);
        parameters.Add("MinPrice", request.MinPrice);
        parameters.Add("MaxPrice", request.MaxPrice);
        parameters.Add("Text", text.Text);
        parameters.Add("Number", text.Number);
        for (var index = 0; index < text.Words.Count; index++)
        {
            parameters.Add($"Word{index}", text.Words[index]);
        }

        return parameters;
    }

    private void CompleteItems(System.Data.IDbConnection connection, IReadOnlyList<PartSearchItemDto> items)
    {
        foreach (var item in items)
        {
            (item.Place, item.Detail) = PartSearchNotes.Split(item.Notes);
        }

        var soldIds = items.Where(item => item.StockQuantity <= 0).Select(item => item.Id).ToArray();
        if (soldIds.Length == 0)
        {
            return;
        }

        var sales = connection.Query<PartSearchSale>(
            """
SELECT sale.PartId, sale.TransactionNumber, sale.UnitPrice, sale.CurrencyCode
FROM
(
    SELECT ti.PartId,
           t.TransactionNumber,
           ti.UnitPrice,
           ti.CurrencyCode,
           Latest = ROW_NUMBER() OVER (PARTITION BY ti.PartId ORDER BY t.TransactionDate DESC, t.Id DESC)
    FROM dbo.TransactionItems ti
    INNER JOIN dbo.Transactions t ON t.Id = ti.TransactionId
    INNER JOIN dbo.TransactionTypes tt ON tt.Id = t.TransactionTypeId
    WHERE ti.PartId IN @PartIds
      AND tt.TypeKey = @SaleType
      AND ISNULL(t.IsReturn, 0) = 0
      AND (@TenantId = 0 OR t.TenantId = @TenantId)
) sale
WHERE sale.Latest = 1;
""",
            new { PartIds = soldIds, SaleType = TransactionTypeKeys.Sale, _tenantContext.TenantId })
            .ToDictionary(sale => sale.PartId);

        foreach (var item in items)
        {
            if (item.StockQuantity <= 0 && sales.TryGetValue(item.Id, out var sale))
            {
                item.SoldInvoiceNumber = sale.TransactionNumber;
                item.SoldPrice = sale.UnitPrice;
                item.SoldCurrency = sale.CurrencyCode;
            }
        }
    }
}
