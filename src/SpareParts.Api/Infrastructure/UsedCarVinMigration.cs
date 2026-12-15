using Dapper;
using SpareParts.Infrastructure.Data;

namespace SpareParts.Api.Infrastructure;

/// <summary>
/// Adds the VIN (17-character chassis number) column to used cars, so each donor vehicle can be
/// matched to its exact manufacturer parts catalog. Named and sized like the VinNumber column on
/// the other vehicle tables (RepairOrders, HalfCutListings, UserVehicles).
/// </summary>
public static class UsedCarVinMigration
{
    public static void EnsureApplied(ISqlConnectionFactory factory)
    {
        using var conn = factory.CreateConnection();
        conn.Execute("""
IF OBJECT_ID('dbo.UsedCars', 'U') IS NOT NULL
   AND COL_LENGTH('dbo.UsedCars', 'VinNumber') IS NULL
BEGIN
    ALTER TABLE dbo.UsedCars ADD VinNumber NVARCHAR(17) NULL;
END;
""");
    }
}
