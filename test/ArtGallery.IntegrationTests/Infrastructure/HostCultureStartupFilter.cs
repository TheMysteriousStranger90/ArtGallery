using System.Globalization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;

namespace ArtGallery.IntegrationTests.Infrastructure;

/// <summary>
/// Runs every request as if the server's machine had a day-first culture. The API must read and write the
/// same formats on every machine, whatever its regional settings are.
/// </summary>
public sealed class HostCultureStartupFilter : IStartupFilter
{
    private static readonly CultureInfo HostCulture = CultureInfo.GetCultureInfo("uk-UA");

    public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next)
    {
        return app =>
        {
            app.Use(async (_, nextMiddleware) =>
            {
                CultureInfo.CurrentCulture = HostCulture;
                CultureInfo.CurrentUICulture = HostCulture;
                await nextMiddleware();
            });
            next(app);
        };
    }
}
