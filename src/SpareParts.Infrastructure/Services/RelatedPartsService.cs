using Dapper;
using SpareParts.Domain.Inventory;
using SpareParts.Infrastructure.Interfaces;

namespace SpareParts.Infrastructure.Services;

/// <summary>
/// Finds the parts that may be the same part as another one: same part number or same name. The
/// compatibility screens score them; this only spares them from reading the whole list.
/// </summary>
public sealed class RelatedPartsService
{
    private const int MaxParts = 500;
    private const int MaxNameWords = 12;

    // Both names lose their punctuation and spaces, so "Door, front" and "Door front" are the same name.
    private const string CompactNameSql = "REPLACE(TRANSLATE(UPPER({0} COLLATE Latin1_General_100_BIN2), N'.,;:/()-_+&', N'           '), N' ', N'')";
    private const string CompactNumberSql = "REPLACE(TRANSLATE(UPPER(ISNULL({0}, N'') COLLATE Latin1_General_100_BIN2), N'.,;:/()-_+&', N'           '), N' ', N'')";

    private readonly ISqlConnectionFactory _factory;
    private readonly ITenantContext _tenantContext;

    public RelatedPartsService(ISqlConnectionFactory factory, ITenantContext tenantContext)
    {
        _factory = factory;
        _tenantContext = tenantContext;
    }

    /// <param name="partId">The part to compare with. It comes first in the answer.</param>
    /// <param name="similar">Also returns parts of the same category with a similar name or from the same car.</param>
    public IReadOnlyList<PartDto> Get(int partId, bool similar)
    {
        using var connection = _factory.CreateConnection();
        var part = connection.QuerySingleOrDefault<PartDto>(
            "SELECT p.Id, p.Name, p.OEMNumber, p.CategoryId, p.UsedCarId FROM dbo.Parts p WHERE p.Id = @PartId AND p.IsActive = 1 AND (@TenantId = 0 OR p.TenantId = @TenantId);",
            new { PartId = partId, _tenantContext.TenantId });
        if (part is null)
        {
            return [];
        }

        var words = similar ? SplitWords(part.Name) : [];
        var parameters = new DynamicParameters();
        parameters.Add("TenantId", _tenantContext.TenantId);
        parameters.Add("PartId", part.Id);
        parameters.Add("Name", part.Name);
        parameters.Add("Number", part.OEMNumber);
        parameters.Add("CategoryId", part.CategoryId);
        parameters.Add("UsedCarId", part.UsedCarId);
        parameters.Add("Similar", similar);
        parameters.Add("MinWords", Math.Max(1, (int)Math.Ceiling(words.Count * 0.66)));
        parameters.Add("Take", MaxParts);
        for (var index = 0; index < words.Count; index++)
        {
            parameters.Add($"Word{index}", words[index]);
        }

        var wordCount = words.Count == 0
            ? "0"
            : string.Join(" + ", words.Select((_, index) => $"CASE WHEN CHARINDEX(@Word{index}, UPPER(p.Name) COLLATE Latin1_General_100_BIN2) > 0 THEN 1 ELSE 0 END"));

        return connection.Query<PartDto>(
            $"""
SET NOCOUNT ON;

DECLARE @CompactName NVARCHAR(400) = {string.Format(CompactNameSql, "@Name")};
DECLARE @CompactNumber NVARCHAR(200) = {string.Format(CompactNumberSql, "@Number")};

SELECT TOP (@Take) p.Id, match.Position
INTO #related
FROM dbo.Parts p
CROSS APPLY
(
    SELECT SameName = CASE WHEN @CompactName <> N'' AND {string.Format(CompactNameSql, "p.Name")} = @CompactName THEN 1 ELSE 0 END,
           SameNumber = CASE WHEN @CompactNumber <> N'' AND {string.Format(CompactNumberSql, "p.OEMNumber")} = @CompactNumber THEN 1 ELSE 0 END,
           SameWords = CASE WHEN @Similar = 1 AND p.CategoryId = @CategoryId THEN {wordCount} ELSE 0 END
) found
CROSS APPLY
(
    SELECT Position = CASE
        WHEN p.Id = @PartId THEN 0
        WHEN found.SameNumber = 1 THEN 1
        WHEN found.SameName = 1 AND p.CategoryId = @CategoryId THEN 2
        WHEN found.SameWords >= @MinWords THEN 3
        WHEN found.SameName = 1 THEN 4
        WHEN @Similar = 1 AND p.CategoryId = @CategoryId AND p.UsedCarId = @UsedCarId THEN 5
    END
) match
WHERE p.IsActive = 1
  AND (@TenantId = 0 OR p.TenantId = @TenantId)
  AND match.Position IS NOT NULL
ORDER BY match.Position, found.SameWords DESC, p.Name, p.Id
OPTION (RECOMPILE);

SELECT {PartListSql.Columns}
FROM #related r
INNER JOIN dbo.Parts p ON p.Id = r.Id
{PartListSql.StockJoin}
ORDER BY r.Position, p.Name, p.Id;
""",
            parameters).AsList();
    }

    private static IReadOnlyList<string> SplitWords(string name)
        => new string(name.Select(letter => char.IsLetterOrDigit(letter) ? char.ToUpperInvariant(letter) : ' ').ToArray())
            .Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Where(word => word.Length > 2)
            .Distinct()
            .Take(MaxNameWords)
            .ToArray();
}
