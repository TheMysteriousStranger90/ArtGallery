using System.Globalization;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;

namespace ArtGallery.WebAPI.Extensions;

public static class RateLimitingExtensions
{
    public const string RegistrationPolicy = "registration";
    public const string AuthenticationPolicy = "authentication";

    private static readonly TimeSpan Window = TimeSpan.FromMinutes(1);

    /// <summary>
    /// Fixed-window limits for the sign-up and sign-in endpoints, counted per client IP address.
    /// Rejected requests get 429 with a <c>Retry-After</c> header.
    /// </summary>
    public static void ConfigureRateLimiting(this WebApplicationBuilder builder)
    {
        builder.Services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.OnRejected = WriteRetryAfterAsync;

            options.AddPolicy(RegistrationPolicy, context => PerClientIp(context, permitLimit: 3));
            options.AddPolicy(AuthenticationPolicy, context => PerClientIp(context, permitLimit: 5));
        });
    }

    private static RateLimitPartition<string> PerClientIp(HttpContext context, int permitLimit)
    {
        var clientIp = context.Connection.RemoteIpAddress?.ToString() ?? "unknown";

        return RateLimitPartition.GetFixedWindowLimiter(clientIp, _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = permitLimit,
            Window = Window,
            QueueLimit = 0
        });
    }

    private static ValueTask WriteRetryAfterAsync(OnRejectedContext context, CancellationToken cancellationToken)
    {
        var retryAfter = context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var leaseRetryAfter)
            ? leaseRetryAfter
            : Window;

        context.HttpContext.Response.Headers.RetryAfter =
            Math.Ceiling(retryAfter.TotalSeconds).ToString(CultureInfo.InvariantCulture);

        return ValueTask.CompletedTask;
    }
}
