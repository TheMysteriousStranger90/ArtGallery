namespace ArtGallery.ClientApp.Services;

/// <summary>One row of the calendar: seven days from Monday, and the exhibitions during them.</summary>
public sealed record CalendarWeek(IReadOnlyList<DateOnly> Days, IReadOnlyList<CalendarBar> Bars)
{
    public int Lanes => Bars.Count == 0 ? 0 : Bars.Max(bar => bar.Lane);
}
