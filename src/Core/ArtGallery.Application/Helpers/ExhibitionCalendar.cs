using System.Globalization;
using System.Text;
using ArtGallery.Domain.Entities;

namespace ArtGallery.Application.Helpers;

/// <summary>Writes exhibitions as an iCalendar file (RFC 5545) with one all-day event each.</summary>
public static class ExhibitionCalendar
{
    // The longest line in bytes, without its line break.
    private const int MaxLineLength = 75;

    public static string Create(IEnumerable<Exhibition> exhibitions, DateTimeOffset now)
    {
        var calendar = new StringBuilder();
        AppendLine(calendar, "BEGIN:VCALENDAR");
        AppendLine(calendar, "VERSION:2.0");
        AppendLine(calendar, "PRODID:-//Art Gallery//Exhibitions//EN");
        AppendLine(calendar, "CALSCALE:GREGORIAN");
        AppendLine(calendar, "X-WR-CALNAME:Art Gallery exhibitions");

        foreach (var exhibition in exhibitions)
        {
            AppendEvent(calendar, exhibition, now);
        }

        AppendLine(calendar, "END:VCALENDAR");
        return calendar.ToString();
    }

    private static void AppendEvent(StringBuilder calendar, Exhibition exhibition, DateTimeOffset now)
    {
        AppendLine(calendar, "BEGIN:VEVENT");
        // The same id every time: importing the file again updates the event instead of adding a second one.
        AppendLine(calendar, $"UID:{exhibition.Id}@art-gallery");
        AppendLine(calendar, $"DTSTAMP:{UtcTime(now.UtcDateTime)}");
        AppendLine(calendar, $"LAST-MODIFIED:{UtcTime(exhibition.LastModifiedDate ?? exhibition.CreatedDate)}");
        AppendLine(calendar, $"DTSTART;VALUE=DATE:{Day(exhibition.StartDate)}");
        // The end of an all-day event is the first day after it.
        AppendLine(calendar, $"DTEND;VALUE=DATE:{Day(exhibition.EndDate.AddDays(1))}");
        AppendLine(calendar, $"SUMMARY:{Escape(exhibition.Title)}");
        AppendText(calendar, "DESCRIPTION", exhibition.Description);
        AppendText(calendar, "LOCATION", Location(exhibition));
        // An exhibition does not make the visitor busy for weeks.
        AppendLine(calendar, "TRANSP:TRANSPARENT");
        AppendLine(calendar, "END:VEVENT");
    }

    private static void AppendText(StringBuilder calendar, string name, string? text)
    {
        if (!string.IsNullOrWhiteSpace(text))
        {
            AppendLine(calendar, $"{name}:{Escape(text)}");
        }
    }

    // The address of a museum already names its city and country.
    private static string? Location(Exhibition exhibition) => exhibition.Museum switch
    {
        null => exhibition.ExternalVenueAddress,
        { Address.Length: > 0 } museum => $"{museum.Name}, {museum.Address}",
        var museum => string.Join(", ", new[] { museum.Name, museum.City?.Name, museum.City?.Country?.Name }
            .Where(part => !string.IsNullOrWhiteSpace(part)))
    };

    private static string Day(DateTime date) => date.ToString("yyyyMMdd", CultureInfo.InvariantCulture);

    private static string UtcTime(DateTime time) =>
        time.ToString("yyyyMMdd'T'HHmmss'Z'", CultureInfo.InvariantCulture);

    private static string Escape(string text) => text.Trim()
        .Replace(@"\", @"\\", StringComparison.Ordinal)
        .Replace(";", @"\;", StringComparison.Ordinal)
        .Replace(",", @"\,", StringComparison.Ordinal)
        .Replace("\r\n", @"\n", StringComparison.Ordinal)
        .Replace("\r", @"\n", StringComparison.Ordinal)
        .Replace("\n", @"\n", StringComparison.Ordinal);

    // A long line continues on the next one after a space. The limit counts bytes, and a character
    // of several bytes must stay in one piece.
    private static void AppendLine(StringBuilder calendar, string line)
    {
        var length = 0;
        foreach (var character in line.EnumerateRunes())
        {
            if (length + character.Utf8SequenceLength > MaxLineLength)
            {
                calendar.Append("\r\n ");
                length = 1;
            }

            calendar.Append(character.ToString());
            length += character.Utf8SequenceLength;
        }

        calendar.Append("\r\n");
    }
}
