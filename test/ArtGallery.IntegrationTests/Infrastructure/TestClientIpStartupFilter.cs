using System.Net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;

namespace ArtGallery.IntegrationTests.Infrastructure;

/// <summary>
/// The in-memory test server has no client IP. This filter runs before the API's own middleware and
/// sets <c>Connection.RemoteIpAddress</c> from the <see cref="HeaderName"/> request header, so tests can
/// act as different clients (for example, for per-IP rate limits). It exists only in the test host.
/// </summary>
public sealed class TestClientIpStartupFilter : IStartupFilter
{
    public const string HeaderName = "X-Test-Client-IP";

    public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next)
    {
        return app =>
        {
            app.Use(async (context, nextMiddleware) =>
            {
                if (context.Request.Headers.TryGetValue(HeaderName, out var value)
                    && IPAddress.TryParse(value.ToString(), out var address))
                {
                    context.Connection.RemoteIpAddress = address;
                }

                await nextMiddleware();
            });

            next(app);
        };
    }
}
