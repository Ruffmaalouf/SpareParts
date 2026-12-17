using SpareParts.Infrastructure.Services;
using Xunit;

namespace SpareParts.ArchitectureTests;

public sealed class PartSearchTextTests
{
    [Fact]
    public void Typed_words_should_be_upper_case_and_unique()
    {
        var text = PartSearchText.Parse("  brake   disc BRAKE ");

        Assert.Equal(["BRAKE", "DISC"], text.Words);
        Assert.Null(text.Number);
    }

    [Theory]
    [InlineData("31100-PLM A02", "31100PLMA02")]
    [InlineData("a 013 154 56 02", "A0131545602")]
    [InlineData("12.31.7.561.003", "12317561003")]
    public void A_part_number_should_be_found_however_it_is_spaced(string typed, string expected)
        => Assert.Equal(expected, PartSearchText.Parse(typed).Number);

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("x5")]
    [InlineData("alternator")]
    public void Text_without_a_real_number_should_not_search_by_number(string? typed)
        => Assert.Null(PartSearchText.Parse(typed).Number);

    [Fact]
    public void A_long_text_should_not_grow_the_query_without_limit()
        => Assert.Equal(PartSearchText.MaxWords, PartSearchText.Parse("a b c d e f g h i j").Words.Count);
}
