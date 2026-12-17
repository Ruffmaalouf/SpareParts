using SpareParts.Infrastructure.Services;
using Xunit;

namespace SpareParts.ArchitectureTests;

public sealed class PartSearchNotesTests
{
    [Fact]
    public void Catalog_notes_should_give_the_place_and_what_makes_the_part_different()
    {
        var (place, detail) = PartSearchNotes.Split("Manufacturer catalog: Engine > Alternator, position 10. 180A. Listed in 2 places.");

        Assert.Equal("Alternator · pos 10", place);
        Assert.Equal("180A", detail);
    }

    [Fact]
    public void A_part_without_a_position_should_still_show_its_diagram()
    {
        var (place, detail) = PartSearchNotes.Split("Manufacturer catalog: Lighting > Headlight. Built until 04/2010.");

        Assert.Equal("Headlight", place);
        Assert.Equal("until 04/2010", detail);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("Small scratch on the left side.")]
    public void Notes_typed_by_hand_should_not_be_read_as_catalog_notes(string? notes)
        => Assert.Equal((string.Empty, string.Empty), PartSearchNotes.Split(notes));

    [Fact]
    public void A_long_detail_should_be_shortened()
    {
        var (_, detail) = PartSearchNotes.Split($"Manufacturer catalog: Body > Door, position 1. {new string('x', 200)}");

        Assert.Equal(60, detail.Length);
        Assert.EndsWith("…", detail);
    }
}
