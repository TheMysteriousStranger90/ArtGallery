using Serilog;

namespace ArtGallery.WebAPI.Extensions;

public static class CorsExtensions
{
    public const string PolicyName = "Open";
    public const string AllowedOriginsConfigurationKey = "Cors:AllowedOrigins";

    // Local Blazor client ports used when Cors:AllowedOrigins is not configured in Development.
    private static readonly string[] DevelopmentOrigins =
    [
        "https://localhost:7179",
        "http://localhost:5181",
        "https://localhost:8083"
    ];

    /// <summary>
    /// Registers the single CORS policy of the API. Origins come from <c>Cors:AllowedOrigins</c>;
    /// in Development the local client ports are used when nothing is configured. Outside Development
    /// an empty list means no cross-origin access.
    /// </summary>
    public static void ConfigureCors(this WebApplicationBuilder builder)
    {
        // Read inside the options callback (at first use), so configuration added after this call,
        // e.g. by the integration test host, is taken into account.
        builder.Services.AddCors(options =>
        {
            var allowedOrigins =
                builder.Configuration.GetSection(AllowedOriginsConfigurationKey).Get<string[]>() ?? [];

            if (allowedOrigins.Length == 0 && builder.Environment.IsDevelopment())
            {
                allowedOrigins = DevelopmentOrigins;
            }

            if (allowedOrigins.Length == 0)
            {
                Log.Warning("{ConfigurationKey} is empty: cross-origin requests are not allowed",
                    AllowedOriginsConfigurationKey);
            }

            options.AddPolicy(PolicyName, policy => policy
                .WithOrigins(allowedOrigins)
                .AllowAnyMethod()
                .AllowAnyHeader()
                .AllowCredentials());
        });
    }
}
