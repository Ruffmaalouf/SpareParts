using SpareParts.Desktop.Wpf.ViewModels;
using SpareParts.Domain.Inventory;
using Xunit;

namespace SpareParts.ManagementTests;

public sealed class InvoiceTabSaleTests
{
    [Fact]
    public void The_paid_amount_should_follow_the_total_until_one_is_typed()
    {
        var sale = CreateSale();

        sale.AddPart(Part(1, 350m));
        sale.AddPart(Part(2, 40.50m));
        Assert.Equal(390.50m, sale.PaidAmount);

        sale.PaidInput = "100";
        sale.AddPart(Part(3, 10m));
        Assert.Equal(100m, sale.PaidAmount);
        Assert.Equal(300.50m, sale.RemainingAmountCounter);
    }

    [Fact]
    public void Later_should_leave_everything_unpaid_and_cash_should_pay_it_again()
    {
        var sale = CreateSale();
        sale.AddPart(Part(1, 150m));

        sale.IsLaterSale = true;
        Assert.Equal(0m, sale.PaidAmount);
        Assert.False(sale.ShowPaidNow);

        sale.IsCashSale = true;
        Assert.Equal(150m, sale.PaidAmount);
    }

    [Fact]
    public void A_line_should_not_go_above_the_stock()
    {
        var sale = CreateSale();
        var part = Part(1, 20m, available: 2);

        Assert.True(sale.AddPart(part));
        Assert.True(sale.AddPart(part));
        Assert.False(sale.AddPart(part));

        Assert.Equal(2, Assert.Single(sale.Items).Quantity);
        Assert.Equal(2, sale.QuantityTaken(1));
    }

    [Fact]
    public void Taking_the_last_one_away_should_remove_the_line()
    {
        var sale = CreateSale();
        sale.AddPart(Part(1, 20m));

        sale.DecreaseItemCommand.Execute(sale.Items[0]);

        Assert.Empty(sale.Items);
        Assert.Equal(0m, sale.PaidAmount);
    }

    [Fact]
    public void A_line_should_show_the_exact_part_number_and_the_car()
    {
        var sale = CreateSale();
        sale.AddPart(Part(1, 20m));

        var line = Assert.Single(sale.Items);
        Assert.Equal("OEM-1", line.PartNumber);
        Assert.Equal("2009 BMW 650I", line.CarName);
    }

    private static InvoiceTabViewModel CreateSale() => new(new StubSalesApiClient(), new RecordingCrudApiClient());

    private static PartSearchItemDto Part(int id, decimal price, int available = 1) => new()
    {
        Id = id,
        ShortName = $"Part {id}",
        OEMNumber = $"OEM-{id}",
        CarName = "2009 BMW 650I",
        SalePrice = price,
        AvailableQuantity = available
    };
}
