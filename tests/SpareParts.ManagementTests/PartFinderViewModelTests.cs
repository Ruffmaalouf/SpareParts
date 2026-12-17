using SpareParts.Desktop.Wpf.ViewModels;
using SpareParts.Domain.Inventory;
using Xunit;

namespace SpareParts.ManagementTests;

public sealed class PartFinderViewModelTests
{
    [Fact]
    public async Task Scanning_an_exact_number_should_add_that_part()
    {
        var (finder, _, chosen) = Create(Part(1, "12317561003", price: 180m), Part(2, "12317561003X", price: 90m));

        finder.Query = "12317 561 003";

        Assert.True(await finder.SubmitAsync());
        Assert.Equal(1, Assert.Single(chosen).Id);
    }

    [Fact]
    public async Task Enter_on_a_fresh_list_with_several_matches_should_not_guess()
    {
        var (finder, _, chosen) = Create(Part(1, "A1", price: 10m), Part(2, "A2", price: 20m));

        finder.Query = "alternator";

        Assert.False(await finder.SubmitAsync());
        Assert.Empty(chosen);
        Assert.Equal(2, finder.Rows.Count);
    }

    [Fact]
    public async Task The_same_number_on_two_cars_should_not_be_guessed()
    {
        var (finder, _, chosen) = Create(Part(1, "A0131545602", price: 10m), Part(2, "A0131545602", price: 20m));

        finder.Query = "A0131545602";

        Assert.False(await finder.SubmitAsync());
        Assert.Empty(chosen);
    }

    [Fact]
    public async Task A_part_without_a_price_should_ask_for_one_then_be_added()
    {
        var (finder, api, chosen) = Create(Part(7, "63117182514"));
        finder.Query = "63117182514";
        await finder.SubmitAsync();
        var row = Assert.Single(finder.Rows);

        Assert.True(row.IsEditingPrice);
        Assert.Empty(chosen);

        row.PriceInput = "40,50";
        finder.SavePriceCommand.Execute(row);

        Assert.Equal((7, 40.50m), Assert.Single(api.SavedPrices));
        Assert.Equal(40.50m, Assert.Single(chosen).SalePrice);
        Assert.False(row.IsEditingPrice);
    }

    [Theory]
    [InlineData("")]
    [InlineData("0")]
    [InlineData("-5")]
    public async Task A_price_that_is_not_above_zero_should_not_be_saved(string typed)
    {
        var (finder, api, chosen) = Create(Part(7, "63117182514"));
        finder.Query = "63117182514";
        await finder.SubmitAsync();
        var row = Assert.Single(finder.Rows);

        row.PriceInput = typed;
        finder.SavePriceCommand.Execute(row);

        Assert.Empty(api.SavedPrices);
        Assert.Empty(chosen);
    }

    [Fact]
    public async Task A_part_that_is_already_fully_in_the_sale_should_not_be_added_again()
    {
        var (finder, _, chosen) = Create(Part(1, "12317561003", price: 180m));
        finder.QuantityInSale = _ => 1;
        finder.Query = "12317561003";

        await finder.SubmitAsync();

        Assert.Empty(chosen);
        Assert.False(Assert.Single(finder.Rows).CanAdd);
    }

    [Fact]
    public async Task Choosing_a_car_should_search_only_that_car()
    {
        var (finder, api, _) = Create(Part(1, "A1", price: 10m));
        await finder.OpenAsync();

        finder.SelectCarCommand.Execute(new PartFinderCarRow { UsedCarId = 2, CarModelId = 5, Name = "BMW 650I" });

        Assert.Equal(2, api.SearchRequests[^1].UsedCarId);
        Assert.True(finder.HasCar);
    }

    [Fact]
    public async Task Arrow_keys_should_stay_inside_the_list()
    {
        var (finder, _, _) = Create(Part(1, "A1"), Part(2, "A2"));
        await finder.OpenAsync();

        finder.MoveSelection(5);
        Assert.Equal(2, finder.SelectedRow?.Part.Id);
        finder.MoveSelection(-9);
        Assert.Equal(1, finder.SelectedRow?.Part.Id);
    }

    private static PartSearchItemDto Part(int id, string number, decimal price = 0m) => new()
    {
        Id = id,
        Name = $"Part {id}",
        ShortName = $"Part {id}",
        OEMNumber = number,
        InternalCode = $"UC-{id}",
        SalePrice = price,
        StockQuantity = 1,
        AvailableQuantity = 1
    };

    private static (PartFinderViewModel Finder, StubPartsApiClient Api, List<PartSearchItemDto> Chosen) Create(params PartSearchItemDto[] parts)
    {
        var api = new StubPartsApiClient
        {
            Search = _ => new PartSearchResultDto { Items = parts, TotalCount = parts.Length }
        };
        var finder = new PartFinderViewModel(api, new RecordingCrudApiClient());
        var chosen = new List<PartSearchItemDto>();
        finder.PartChosen += chosen.Add;
        return (finder, api, chosen);
    }
}
