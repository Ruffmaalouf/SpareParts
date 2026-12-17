using Dapper;
using SpareParts.Domain.Cars;
using SpareParts.Infrastructure.Interfaces;

namespace SpareParts.Infrastructure.Services;

/// <summary>
/// Read-only access to the manufacturer parts catalog loaded per used car
/// (dbo.UsedCarCatalogParts): browse car → group → diagram → parts, and search
/// a part number or name across every car. The catalog table carries no tenant
/// column, so every query reaches it through dbo.UsedCars and its tenant filter.
/// </summary>
public sealed class UsedCarCatalogService
{
    private const int SearchLineLimit = 500;
    private const int MinSearchLength = 2;
    private const int MaxSearchLength = 60;
    private const int MinPartNumberSearchLength = 3;

    // The web app only loads images over https; the catalog files store this host as http.
    private const string DiagramImageUrlSql =
        @"CASE WHEN p.DiagramImageUrl LIKE N'http://ci.catcar.info/%'
               THEN N'https://' + SUBSTRING(p.DiagramImageUrl, 8, 500)
               ELSE p.DiagramImageUrl END";

    // Some catalog notes end in the source site's literal "Footnotes: Array" placeholder; it carries no information.
    private const string CommentSql =
        @"NULLIF(LTRIM(RTRIM(REPLACE(REPLACE(p.Comment, N'; Footnotes: Array', N''), N'Footnotes: Array', N''))), N'')";

    private readonly ISqlConnectionFactory _factory;
    private readonly ITenantContext _tenantContext;

    public UsedCarCatalogService(ISqlConnectionFactory factory, ITenantContext tenantContext)
    {
        _factory = factory;
        _tenantContext = tenantContext;
    }

    public UsedCarCatalogOverviewDto GetOverview()
    {
        var tenantId = _tenantContext.TenantId;
        using var conn = _factory.CreateConnection();

        var totalCars = conn.ExecuteScalar<int>(
            "SELECT COUNT(*) FROM dbo.UsedCars WHERE (@TenantId = 0 OR TenantId = @TenantId);",
            new { TenantId = tenantId });

        var cars = conn.Query<UsedCarCatalogCarDto>(
            @"SELECT uc.Id AS UsedCarId,
                     COALESCE(cb.Name, N'') AS Brand,
                     COALESCE(cm.Name, N'') AS Model,
                     uc.ModelYear,
                     uc.VinNumber,
                     c.CatalogModel,
                     c.PartLines,
                     c.PartNumbers,
                     c.Diagrams,
                     c.Groups
              FROM (
                  SELECT p.UsedCarId,
                         MIN(p.CatalogModel) AS CatalogModel,
                         COUNT(*) AS PartLines,
                         COUNT(DISTINCT p.PartNumber) AS PartNumbers,
                         COUNT(DISTINCT CONCAT(p.GroupCode, N'|', p.DiagramCode)) AS Diagrams,
                         COUNT(DISTINCT p.GroupCode) AS Groups
                  FROM dbo.UsedCarCatalogParts p
                  GROUP BY p.UsedCarId
              ) c
              INNER JOIN dbo.UsedCars uc ON uc.Id = c.UsedCarId
              LEFT JOIN dbo.CarModels cm ON cm.Id = uc.CarModelId
              LEFT JOIN dbo.CarBrands cb ON cb.Id = cm.CarBrandId
              WHERE (@TenantId = 0 OR uc.TenantId = @TenantId)
              ORDER BY uc.Id;",
            new { TenantId = tenantId }).ToList();

        return new UsedCarCatalogOverviewDto { TotalCars = totalCars, Cars = cars };
    }

    public IEnumerable<UsedCarCatalogGroupDto> GetGroups(int usedCarId)
    {
        using var conn = _factory.CreateConnection();
        return conn.Query<UsedCarCatalogGroupDto>(
            @"SELECT COALESCE(p.GroupCode, N'') AS GroupCode,
                     COALESCE(MIN(p.GroupName), N'') AS GroupName,
                     COUNT(*) AS PartLines,
                     COUNT(DISTINCT p.DiagramCode) AS Diagrams
              FROM dbo.UsedCarCatalogParts p
              INNER JOIN dbo.UsedCars uc ON uc.Id = p.UsedCarId
              WHERE p.UsedCarId = @UsedCarId
                AND (@TenantId = 0 OR uc.TenantId = @TenantId)
              GROUP BY p.GroupCode
              ORDER BY MIN(p.Id);",
            new { UsedCarId = usedCarId, TenantId = _tenantContext.TenantId }).ToList();
    }

    public IEnumerable<UsedCarCatalogDiagramDto> GetDiagrams(int usedCarId, string? groupCode)
    {
        using var conn = _factory.CreateConnection();
        return conn.Query<UsedCarCatalogDiagramDto>(
            $@"SELECT COALESCE(p.DiagramCode, N'') AS DiagramCode,
                      COALESCE(MIN(p.DiagramName), N'') AS DiagramName,
                      COUNT(*) AS PartLines,
                      MIN({DiagramImageUrlSql}) AS DiagramImageUrl
               FROM dbo.UsedCarCatalogParts p
               INNER JOIN dbo.UsedCars uc ON uc.Id = p.UsedCarId
               WHERE p.UsedCarId = @UsedCarId
                 AND COALESCE(p.GroupCode, N'') = @GroupCode
                 AND (@TenantId = 0 OR uc.TenantId = @TenantId)
               GROUP BY p.DiagramCode
               ORDER BY MIN(p.Id);",
            new { UsedCarId = usedCarId, GroupCode = groupCode?.Trim() ?? string.Empty, TenantId = _tenantContext.TenantId }).ToList();
    }

    public IEnumerable<UsedCarCatalogPartDto> GetParts(int usedCarId, string? groupCode, string? diagramCode)
    {
        using var conn = _factory.CreateConnection();
        return conn.Query<UsedCarCatalogPartDto>(
            $@"SELECT p.Id,
                      p.Position,
                      p.PartName,
                      p.PartNumber,
                      p.Quantity,
                      p.ProductionDate,
                      {CommentSql} AS Comment
               FROM dbo.UsedCarCatalogParts p
               INNER JOIN dbo.UsedCars uc ON uc.Id = p.UsedCarId
               WHERE p.UsedCarId = @UsedCarId
                 AND COALESCE(p.GroupCode, N'') = @GroupCode
                 AND COALESCE(p.DiagramCode, N'') = @DiagramCode
                 AND (@TenantId = 0 OR uc.TenantId = @TenantId)
               ORDER BY p.Id;",
            new
            {
                UsedCarId = usedCarId,
                GroupCode = groupCode?.Trim() ?? string.Empty,
                DiagramCode = diagramCode?.Trim() ?? string.Empty,
                TenantId = _tenantContext.TenantId
            }).ToList();
    }

    public UsedCarCatalogSearchResultDto Search(string? query)
    {
        var text = (query ?? string.Empty).Trim();
        if (text.Length < MinSearchLength)
        {
            throw new ValidationException($"Type at least {MinSearchLength} characters to search the catalog.");
        }

        if (text.Length > MaxSearchLength)
        {
            throw new ValidationException($"Search text cannot be longer than {MaxSearchLength} characters.");
        }

        // Part numbers are matched without spaces and dashes, so "A 204 423 15 12" finds A2044231512.
        var compact = new string(text.Where(char.IsLetterOrDigit).ToArray());
        var parameters = new
        {
            TenantId = _tenantContext.TenantId,
            Take = SearchLineLimit,
            NameLike = $"%{EscapeLike(text)}%",
            NumberLike = compact.Length >= MinPartNumberSearchLength ? $"%{EscapeLike(compact)}%" : null
        };

        const string where =
            @"FROM dbo.UsedCarCatalogParts p
              INNER JOIN dbo.UsedCars uc ON uc.Id = p.UsedCarId
              LEFT JOIN dbo.CarModels cm ON cm.Id = uc.CarModelId
              LEFT JOIN dbo.CarBrands cb ON cb.Id = cm.CarBrandId
              WHERE (@TenantId = 0 OR uc.TenantId = @TenantId)
                AND (p.PartName LIKE @NameLike ESCAPE N'\'
                     OR (@NumberLike IS NOT NULL
                         AND REPLACE(REPLACE(p.PartNumber, N'-', N''), N' ', N'') LIKE @NumberLike ESCAPE N'\'))";

        using var conn = _factory.CreateConnection();
        var totalLines = conn.ExecuteScalar<int>($"SELECT COUNT(*) {where};", parameters);
        var lines = conn.Query<UsedCarCatalogSearchLineDto>(
            $@"SELECT TOP (@Take)
                      p.UsedCarId,
                      COALESCE(cb.Name, N'') AS Brand,
                      COALESCE(cm.Name, N'') AS Model,
                      uc.ModelYear,
                      p.GroupCode,
                      p.GroupName,
                      p.DiagramCode,
                      p.DiagramName,
                      p.Position,
                      p.PartName,
                      p.PartNumber,
                      p.Quantity,
                      {CommentSql} AS Comment,
                      {DiagramImageUrlSql} AS DiagramImageUrl
               {where}
               ORDER BY p.PartNumber, p.UsedCarId, p.Id;",
            parameters).ToList();

        return new UsedCarCatalogSearchResultDto { Query = text, TotalLines = totalLines, Lines = lines };
    }

    private static string EscapeLike(string value)
        => value.Replace(@"\", @"\\").Replace("%", @"\%").Replace("_", @"\_").Replace("[", @"\[");
}
