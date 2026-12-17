using SpareParts.Desktop.Wpf.ViewModels;
using Xunit;

namespace SpareParts.ManagementTests;

public sealed class PartFinderTextTests
{
    [Theory]
    [InlineData("12.50", 12.50)]
    [InlineData("12,50", 12.50)]
    [InlineData("12,5", 12.5)]
    [InlineData("1,250", 1250)]
    [InlineData("1,250.75", 1250.75)]
    [InlineData("1,250,000", 1250000)]
    [InlineData(" 80 ", 80)]
    public void A_typed_amount_should_be_read_the_way_it_was_meant(string typed, double expected)
    {
        Assert.True(PartFinderText.TryReadAmount(typed, out var value));
        Assert.Equal((decimal)expected, value);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("abc")]
    public void Text_that_is_not_an_amount_should_be_refused(string? typed)
        => Assert.False(PartFinderText.TryReadAmount(typed, out _));

    [Theory]
    [InlineData(150, "150")]
    [InlineData(1250, "1,250")]
    [InlineData(40.5, "40.50")]
    public void An_amount_should_show_cents_only_when_there_are_some(double value, string expected)
        => Assert.Equal(expected, PartFinderText.Amount((decimal)value));
}
