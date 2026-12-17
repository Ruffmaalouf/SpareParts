using Dapper;
using Microsoft.Data.SqlClient;
using SpareParts.Api.Infrastructure;
using SpareParts.Infrastructure.Data;
using Testcontainers.MsSql;

namespace SpareParts.IntegrationTests;

/// <summary>
/// SQL Server fixture for the linked WhatsApp number. The message tables come from the app's own
/// migrations, so the migrations are tested too. Uses a container, or, where Docker is absent, the
/// server named in SPAREPARTS_TEST_SQLSERVER. That server must be a disposable one: a new database
/// is created on it for every test and left for the server's owner to discard.
/// </summary>
internal sealed class WhatsAppTestDatabase : IAsyncDisposable
{
    private const string ServerVariable = "SPAREPARTS_TEST_SQLSERVER";
    private MsSqlContainer? _container;

    public bool IsAvailable { get; private set; }
    public SqlConnectionFactory Factory { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        var server = Environment.GetEnvironmentVariable(ServerVariable);
        if (string.IsNullOrWhiteSpace(server))
        {
            try
            {
                _container = new MsSqlBuilder()
                    .WithImage("mcr.microsoft.com/mssql/server:2022-latest")
                    .WithCleanUp(true)
                    .Build();
                await _container.StartAsync();
                server = _container.GetConnectionString();
            }
            catch (Exception)
            {
                return;
            }
        }

        var databaseName = $"SparePartsWhatsAppTest_{Guid.NewGuid():N}";
        await using (var connection = new SqlConnection(server))
        {
            await connection.ExecuteAsync($"CREATE DATABASE [{databaseName}];");
        }

        Factory = new SqlConnectionFactory(
            new SqlConnectionStringBuilder(server) { InitialCatalog = databaseName }.ConnectionString);
        CreateSchema();
        IsAvailable = true;
    }

    private void CreateSchema()
    {
        using (var connection = Factory.CreateConnection())
        {
            connection.Execute(
                """
                CREATE TABLE dbo.Users (Id INT NOT NULL PRIMARY KEY);
                INSERT INTO dbo.Users (Id) VALUES (7);

                CREATE TABLE dbo.Customers
                (
                    Id INT IDENTITY(1,1) NOT NULL PRIMARY KEY, TenantId INT NOT NULL, Name NVARCHAR(200) NOT NULL,
                    Phone NVARCHAR(50) NULL, Email NVARCHAR(200) NULL, Address NVARCHAR(400) NULL,
                    TaxNumber NVARCHAR(50) NULL, OpeningBalance DECIMAL(19,4) NOT NULL DEFAULT (0),
                    CreditLimit DECIMAL(19,4) NULL
                );
                CREATE TABLE dbo.Suppliers
                (
                    Id INT IDENTITY(1,1) NOT NULL PRIMARY KEY, TenantId INT NOT NULL, Name NVARCHAR(200) NOT NULL,
                    Phone NVARCHAR(50) NULL, Email NVARCHAR(200) NULL, Address NVARCHAR(400) NULL,
                    TaxNumber NVARCHAR(50) NULL, OpeningBalance DECIMAL(19,4) NOT NULL DEFAULT (0)
                );
                INSERT INTO dbo.Customers (TenantId, Name, Phone)
                VALUES (1, N'Rami', N'03 884 219'), (2, N'Other shop customer', N'70 448 906');
                """);
        }

        CommunicationsMigration.EnsureApplied(Factory);
        using (var connection = Factory.CreateConnection())
        {
            connection.Execute("ALTER TABLE dbo.OutboundMessages ADD TenantId INT NULL;");
        }

        // Twice, because migrations must be safe to run again.
        WhatsAppSyncMigration.EnsureApplied(Factory);
        WhatsAppSyncMigration.EnsureApplied(Factory);
    }

    public async ValueTask DisposeAsync()
    {
        if (_container != null)
        {
            await _container.DisposeAsync();
        }
    }
}
