using Dapper;
using SpareParts.Infrastructure.Data;

namespace SpareParts.Api.Infrastructure;

/// <summary>
/// Creates dbo.UsedCarCatalogParts: the manufacturer parts-catalog lines pulled for each used car
/// (one row per catalog line, with its group, diagram, position and manufacturer part number).
/// This is reference data describing what the car is built from; it is not stock, so it is kept
/// apart from dbo.Parts and from the dbo.VehicleExpectedPartCandidates approval queue.
/// Rows belong to a used car and take their tenant from it, like the other UsedCars child tables.
/// The catalog's own free-text values (quantity, production date) are stored as text.
/// </summary>
public static class UsedCarCatalogPartsMigration
{
    public static void EnsureApplied(ISqlConnectionFactory factory)
    {
        using var conn = factory.CreateConnection();
        conn.Execute("""
IF OBJECT_ID('dbo.UsedCars', 'U') IS NOT NULL
   AND OBJECT_ID('dbo.UsedCarCatalogParts', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.UsedCarCatalogParts
    (
        Id              INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_UsedCarCatalogParts PRIMARY KEY,
        UsedCarId       INT            NOT NULL,
        Brand           NVARCHAR(60)   NOT NULL,
        CatalogModel    NVARCHAR(200)  NULL,
        GroupCode       NVARCHAR(40)   NULL,
        GroupName       NVARCHAR(300)  NULL,
        DiagramCode     NVARCHAR(60)   NULL,
        DiagramName     NVARCHAR(1000) NULL,
        Position        NVARCHAR(40)   NULL,
        PartName        NVARCHAR(500)  NULL,
        PartNumber      NVARCHAR(60)   NOT NULL,
        Quantity        NVARCHAR(40)   NULL,
        ProductionDate  NVARCHAR(200)  NULL,
        Comment         NVARCHAR(MAX)  NULL,
        DiagramImageUrl NVARCHAR(500)  NULL,
        CreatedAt       DATETIME2(0)   NOT NULL CONSTRAINT DF_UsedCarCatalogParts_CreatedAt DEFAULT SYSUTCDATETIME(),
        CONSTRAINT FK_UsedCarCatalogParts_UsedCars FOREIGN KEY (UsedCarId) REFERENCES dbo.UsedCars (Id)
    );

    CREATE INDEX IX_UsedCarCatalogParts_UsedCarId ON dbo.UsedCarCatalogParts (UsedCarId, GroupCode);
    CREATE INDEX IX_UsedCarCatalogParts_PartNumber ON dbo.UsedCarCatalogParts (PartNumber) INCLUDE (UsedCarId, PartName);
END;
""");
    }
}
