namespace ArtGallery.ClientApp.Services;

/// <param name="Number">19 for the years 1801 to 1900.</param>
/// <param name="Years">The years with paintings, oldest first.</param>
public sealed record TimelineCentury(int Number, IReadOnlyList<TimelineYear> Years)
{
    public string Name => $"{Number}{Suffix} century";

    public int Count => Years.Sum(year => year.Paintings.Count);

    private string Suffix => (Number % 100, Number % 10) switch
    {
        (11 or 12 or 13, _) => "th",
        (_, 1) => "st",
        (_, 2) => "nd",
        (_, 3) => "rd",
        _ => "th"
    };
}
