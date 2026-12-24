using ArtGallery.ClientApp.Services;
using FluentAssertions;

namespace ArtGallery.ClientApp.Tests;

public sealed class MonthCalendarTests
{
    // March 2027 begins on a Monday and ends on a Wednesday.
    private static readonly DateOnly March = new(2027, 3, 1);

    [Fact]
    public void Build_AnyMonth_StartsOnMondayAndCoversEveryDay()
    {
        var february = MonthCalendar.Build(new DateOnly(2026, 2, 14), []); // begins on a Sunday

        february.Should().HaveCount(5).And.OnlyContain(week => week.Days.Count == 7);
        february[0].Days[0].Should().Be(new DateOnly(2026, 1, 26));
        february[^1].Days[^1].Should().Be(new DateOnly(2026, 3, 1));
    }

    [Fact]
    public void Build_WithExhibitionOverSeveralWeeks_CutsItAtTheWeeks()
    {
        var weeks = MonthCalendar.Build(March, [Exhibition((3, 5), (3, 16))]);

        weeks.SelectMany(week => week.Bars).Select(bar => (bar.Column, bar.Span, bar.StartsHere, bar.EndsHere))
            .Should().Equal((5, 3, true, false), (1, 7, false, false), (1, 2, false, true));
    }

    [Fact]
    public void Build_WithOverlappingExhibitions_PutsThemInDifferentLanes()
    {
        var weeks = MonthCalendar.Build(March,
            [Exhibition((3, 1), (3, 2)), Exhibition((3, 2), (3, 4)), Exhibition((3, 3), (3, 7))]);

        weeks[0].Bars.Select(bar => bar.Lane).Should().Equal(1, 2, 1);
        weeks[0].Lanes.Should().Be(2);
        weeks[1].Lanes.Should().Be(0);
    }

    [Fact]
    public void During_ReturnsExhibitionsOpenOnAnyDayOfTheMonth()
    {
        var endsOnTheFirst = Exhibition((2, 1), (3, 1));
        var beginsOnTheLast = Exhibition((3, 31), (5, 1));
        var before = Exhibition((2, 1), (2, 28));
        var after = Exhibition((4, 1), (4, 2));

        MonthCalendar.During(March, [after, beginsOnTheLast, before, endsOnTheFirst])
            .Should().Equal(endsOnTheFirst, beginsOnTheLast);
    }

    private static ExhibitionDto Exhibition((int Month, int Day) start, (int Month, int Day) end) => new()
    {
        Id = Guid.NewGuid(),
        StartDate = new DateTimeOffset(2027, start.Month, start.Day, 0, 0, 0, TimeSpan.Zero),
        EndDate = new DateTimeOffset(2027, end.Month, end.Day, 0, 0, 0, TimeSpan.Zero)
    };
}
