using System.Globalization;
using ArtGallery.ClientApp.Services;
using FluentAssertions;

namespace ArtGallery.ClientApp.Tests;

public sealed class ExhibitionDatesTests
{
    [Theory]
    [InlineData("2027-03-03", "2027-06-12", "March 3 – June 12, 2027")]
    [InlineData("2026-11-20", "2027-02-01", "November 20, 2026 – February 1, 2027")]
    [InlineData("2027-03-03", "2027-03-28", "March 3 – 28, 2027")]
    [InlineData("2027-03-03", "2027-03-03", "March 3, 2027")]
    public void Format_LeavesOutWhatRepeats(string start, string end, string expected)
    {
        ExhibitionDates.Format(Day(start), Day(end)).Should().Be(expected);
    }

    private static DateTimeOffset Day(string date) => DateTimeOffset.Parse(date, CultureInfo.InvariantCulture);
}
