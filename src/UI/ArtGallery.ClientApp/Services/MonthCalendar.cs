namespace ArtGallery.ClientApp.Services;

/// <summary>Lays exhibitions out on the weeks of a month.</summary>
public static class MonthCalendar
{
    /// <summary>The weeks that contain a day of the month, with the exhibitions of each week.</summary>
    public static IReadOnlyList<CalendarWeek> Build(DateOnly month, IEnumerable<ExhibitionDto> exhibitions)
    {
        var first = new DateOnly(month.Year, month.Month, 1);
        var last = first.AddMonths(1).AddDays(-1);

        // The same order in every week keeps an exhibition in its lane as far as possible.
        var ordered = exhibitions.OrderBy(exhibition => exhibition.StartDate)
            .ThenByDescending(exhibition => exhibition.EndDate)
            .ThenBy(exhibition => exhibition.Id)
            .ToList();

        var weeks = new List<CalendarWeek>();
        for (var monday = first.AddDays(-DaysSinceMonday(first)); monday <= last; monday = monday.AddDays(7))
        {
            var days = Enumerable.Range(0, 7).Select(monday.AddDays).ToList();
            weeks.Add(new CalendarWeek(days, BarsOf(monday, ordered)));
        }

        return weeks;
    }

    /// <summary>The exhibitions open on at least one day of the month, in the order they begin.</summary>
    public static IReadOnlyList<ExhibitionDto> During(DateOnly month, IEnumerable<ExhibitionDto> exhibitions)
    {
        var first = new DateOnly(month.Year, month.Month, 1);
        var next = first.AddMonths(1);
        return exhibitions.Where(exhibition => Start(exhibition) < next && End(exhibition) >= first)
            .OrderBy(exhibition => exhibition.StartDate)
            .ToList();
    }

    public static DateOnly Start(ExhibitionDto exhibition) => DateOnly.FromDateTime(exhibition.StartDate.Date);

    private static DateOnly End(ExhibitionDto exhibition) => DateOnly.FromDateTime(exhibition.EndDate.Date);

    private static List<CalendarBar> BarsOf(DateOnly monday, List<ExhibitionDto> exhibitions)
    {
        var sunday = monday.AddDays(6);
        var bars = new List<CalendarBar>();
        var laneEnds = new List<int>(); // the last taken column of each lane

        foreach (var exhibition in exhibitions)
        {
            var (start, end) = (Start(exhibition), End(exhibition));
            if (start > sunday || end < monday)
            {
                continue;
            }

            var column = Math.Max(start.DayNumber - monday.DayNumber, 0) + 1;
            var lastColumn = Math.Min(end.DayNumber - monday.DayNumber, 6) + 1;

            var lane = laneEnds.FindIndex(taken => taken < column);
            if (lane < 0)
            {
                lane = laneEnds.Count;
                laneEnds.Add(0);
            }

            laneEnds[lane] = lastColumn;
            bars.Add(new CalendarBar(exhibition, column, lastColumn - column + 1, lane + 1, start >= monday, end <= sunday));
        }

        return bars;
    }

    private static int DaysSinceMonday(DateOnly date) => ((int)date.DayOfWeek + 6) % 7;
}
