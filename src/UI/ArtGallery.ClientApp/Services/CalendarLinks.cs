using ArtGallery.ClientApp.Constants;

namespace ArtGallery.ClientApp.Services;

/// <summary>Addresses of the .ics files. The browser downloads them; calendar apps can subscribe to them.</summary>
public static class CalendarLinks
{
    /// <summary>All current and upcoming exhibitions.</summary>
    public static string AllExhibitions => $"{Api}/api/exhibitions/calendar.ics";

    private static string Api => Const.DefaultApiUrl.TrimEnd('/');

    public static string Exhibition(Guid id) => $"{Api}/api/exhibitions/{id}/calendar.ics";
}
