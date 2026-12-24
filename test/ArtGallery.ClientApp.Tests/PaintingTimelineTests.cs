using ArtGallery.ClientApp.Services;
using FluentAssertions;

namespace ArtGallery.ClientApp.Tests;

public sealed class PaintingTimelineTests
{
    [Fact]
    public void Group_PutsYearsIntoTheirCenturies()
    {
        TimelinePaintingDto[] paintings =
            [Painting(1901), Painting(1484), Painting(1900), Painting(1801), Painting(1900)];

        var centuries = PaintingTimeline.Group(paintings);

        centuries.Select(century => century.Number).Should().Equal(15, 19, 20);
        centuries[1].Years.Select(year => (year.Year, year.Paintings.Count)).Should().Equal((1801, 1), (1900, 2));
        centuries[1].Count.Should().Be(3);
    }

    [Fact]
    public void Group_WithoutAYear_LeavesThePaintingOut()
    {
        PaintingTimeline.Group([Painting(0)]).Should().BeEmpty();
    }

    [Theory]
    [InlineData(1, "1st century")]
    [InlineData(2, "2nd century")]
    [InlineData(3, "3rd century")]
    [InlineData(12, "12th century")]
    [InlineData(20, "20th century")]
    [InlineData(21, "21st century")]
    public void Name_OfACentury_HasTheRightEnding(int number, string expected)
    {
        new TimelineCentury(number, []).Name.Should().Be(expected);
    }

    private static TimelinePaintingDto Painting(int year) => new() { Id = Guid.NewGuid(), CreationYear = year };
}
