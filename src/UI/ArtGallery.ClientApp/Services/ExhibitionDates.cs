using System.Globalization;

namespace ArtGallery.ClientApp.Services;

public static class ExhibitionDates
{
    /// <summary>Formats a period without repeating the month or year: "March 3 – 28, 2027".</summary>
    public static string Format(DateTimeOffset start, DateTimeOffset end)
    {
        var (first, last) = (start.Date, end.Date);

        var opening = first switch
        {
            _ when first == last => null,
            _ when first.Year != last.Year => "MMMM d, yyyy",
            _ => "MMMM d"
        };
        var closing = first != last && (first.Year, first.Month) == (last.Year, last.Month)
            ? "%d, yyyy"
            : "MMMM d, yyyy";

        var closingText = last.ToString(closing, CultureInfo.InvariantCulture);
        return opening is null
            ? closingText
            : $"{first.ToString(opening, CultureInfo.InvariantCulture)} – {closingText}";
    }
}
