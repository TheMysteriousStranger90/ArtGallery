namespace ArtGallery.ClientApp.Services;

public static class PaintingTimeline
{
    /// <summary>Groups paintings by century and year, oldest first. Paintings without a year are left out.</summary>
    public static IReadOnlyList<TimelineCentury> Group(IEnumerable<TimelinePaintingDto> paintings) =>
        paintings.Where(painting => painting.CreationYear > 0)
            .GroupBy(painting => painting.CreationYear)
            .OrderBy(year => year.Key)
            .Select(year => new TimelineYear(year.Key, year.ToList()))
            .GroupBy(year => (year.Year - 1) / 100 + 1)
            .Select(century => new TimelineCentury(century.Key, century.ToList()))
            .ToList();
}
