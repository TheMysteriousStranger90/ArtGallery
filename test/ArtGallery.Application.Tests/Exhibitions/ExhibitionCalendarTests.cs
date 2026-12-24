using System.Text;
using ArtGallery.Application.Helpers;
using ArtGallery.Domain.Entities;
using FluentAssertions;

namespace ArtGallery.Application.Tests.Exhibitions;

public sealed class ExhibitionCalendarTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 24, 15, 30, 0, TimeSpan.Zero);

    [Fact]
    public void Create_WithOneExhibition_WritesAnAllDayEvent()
    {
        var exhibition = CreateExhibition();

        var calendar = ExhibitionCalendar.Create([exhibition], Now);

        calendar.Should().Be(string.Join("\r\n",
            "BEGIN:VCALENDAR",
            "VERSION:2.0",
            "PRODID:-//Art Gallery//Exhibitions//EN",
            "CALSCALE:GREGORIAN",
            "X-WR-CALNAME:Art Gallery exhibitions",
            "BEGIN:VEVENT",
            "UID:7b1f0f3e-51f5-4c55-9a43-0c7d6f1f2a10@art-gallery",
            "DTSTAMP:20261224T153000Z",
            "LAST-MODIFIED:20261201T080000Z",
            "DTSTART;VALUE=DATE:20270310",
            "DTEND;VALUE=DATE:20270402", // exclusive: the last day is April 1
            "SUMMARY:Sea and storm",
            "DESCRIPTION:Two rooms.",
            "LOCATION:1 Test Street",
            "TRANSP:TRANSPARENT",
            "END:VEVENT",
            "END:VCALENDAR",
            ""));
    }

    [Theory]
    [InlineData("Piazzale degli Uffizi 6, Florence", @"Uffizi Gallery\, Piazzale degli Uffizi 6\, Florence")]
    [InlineData("", @"Uffizi Gallery\, Florence\, Italy")]
    public void Create_WithAMuseum_WritesItsPlaceOnce(string address, string expected)
    {
        var exhibition = CreateExhibition();
        exhibition.ExternalVenueAddress = null;
        exhibition.Museum = new Museum
        {
            Name = "Uffizi Gallery",
            Address = address,
            City = new City { Name = "Florence", Country = new Country { Name = "Italy" } }
        };

        Unfold(ExhibitionCalendar.Create([exhibition], Now)).Should()
            .Contain($"LOCATION:{expected}\r\n");
    }

    [Fact]
    public void Create_WithSpecialCharacters_EscapesThem()
    {
        var exhibition = CreateExhibition();
        exhibition.Title = @"Light; shadow, and \ line";
        exhibition.Description = "First.\r\nSecond.\nBEGIN:VEVENT";

        var calendar = Unfold(ExhibitionCalendar.Create([exhibition], Now));

        calendar.Should().Contain(@"SUMMARY:Light\; shadow\, and \\ line" + "\r\n");
        calendar.Should().Contain(@"DESCRIPTION:First.\nSecond.\nBEGIN:VEVENT" + "\r\n");
    }

    [Fact]
    public void Create_WithLongText_FoldsLinesAt75BytesWithoutBreakingCharacters()
    {
        var exhibition = CreateExhibition();
        exhibition.Description = string.Concat(Enumerable.Repeat("Девятый вал 🌊 ", 30));

        var calendar = ExhibitionCalendar.Create([exhibition], Now);

        calendar.Split("\r\n").Should().OnlyContain(line => Encoding.UTF8.GetByteCount(line) <= 75);
        Unfold(calendar).Should().Contain("DESCRIPTION:" + exhibition.Description.Trim());
    }

    private static string Unfold(string calendar) => calendar.Replace("\r\n ", "", StringComparison.Ordinal);

    private static Exhibition CreateExhibition() => new()
    {
        Id = Guid.Parse("7b1f0f3e-51f5-4c55-9a43-0c7d6f1f2a10"),
        Title = "Sea and storm",
        Description = "Two rooms.",
        StartDate = new DateTime(2027, 3, 10),
        EndDate = new DateTime(2027, 4, 1),
        ExternalVenueAddress = "1 Test Street",
        LastModifiedDate = new DateTime(2026, 12, 1, 8, 0, 0)
    };
}
