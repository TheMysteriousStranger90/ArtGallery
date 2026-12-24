using System.Globalization;
using Microsoft.AspNetCore.Localization;

namespace ArtGallery.WebAPI.Extensions;

public static class RequestCultureExtensions
{
    /// <summary>
    /// Handles every request with the invariant culture. MVC reads form fields (dates, numbers) with the
    /// current culture, which otherwise comes from the regional settings of the server's machine: the
    /// client's "07/29/1817" was rejected wherever the day comes first.
    /// </summary>
    public static IApplicationBuilder UseInvariantRequestCulture(this IApplicationBuilder app)
    {
        return app.UseRequestLocalization(new RequestLocalizationOptions
        {
            DefaultRequestCulture = new RequestCulture(CultureInfo.InvariantCulture),
            SupportedCultures = [CultureInfo.InvariantCulture],
            SupportedUICultures = [CultureInfo.InvariantCulture],
            RequestCultureProviders = []
        });
    }
}
