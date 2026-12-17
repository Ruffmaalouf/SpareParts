using SpareParts.Domain.Inventory;
using Xunit;

namespace SpareParts.ArchitectureTests;

/// <summary>The order and status come from the address bar, so only known words may reach the query.</summary>
public sealed class PartSearchFilterTests
{
    [Theory]
    [InlineData("code", PartSearchSort.Code)]
    [InlineData(" LowStock ", PartSearchSort.LowStock)]
    [InlineData("PRICING", PartSearchSort.Pricing)]
    [InlineData("Name; DROP TABLE Parts", null)]
    [InlineData("", null)]
    [InlineData(null, null)]
    public void Only_known_orders_should_be_used(string? typed, string? expected)
        => Assert.Equal(expected, PartSearchSort.Normalize(typed));

    [Theory]
    [InlineData("donor", PartSearchStatus.Donor)]
    [InlineData(" Margin ", PartSearchStatus.MarginWatch)]
    [InlineData("1=1", null)]
    [InlineData(null, null)]
    public void Only_known_statuses_should_be_used(string? typed, string? expected)
        => Assert.Equal(expected, PartSearchStatus.Normalize(typed));
}
