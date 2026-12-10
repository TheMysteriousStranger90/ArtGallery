using ArtGallery.WebAPI.Services;
using Prometheus;

namespace ArtGallery.WebAPI.Extensions;

public static class MonitoringExtensions
{
    public const string MetricsPortConfigurationKey = "Metrics:Port";

    public static void ConfigureMonitoring(this WebApplicationBuilder builder)
    {
        builder.Services.AddErrorNotifier();
        builder.Services.AddHostedService<HealthCheckMonitorService>();

        // Prometheus scrapes /metrics on a port of its own (9091 in Docker), which is not published:
        // the metrics never share the public port.
        var metricsPort = builder.Configuration.GetValue<ushort?>(MetricsPortConfigurationKey);
        if (metricsPort is not null)
        {
            builder.Services.AddMetricServer(options => options.Port = metricsPort.Value);
        }
    }

    /// <summary>
    /// Without a metrics port, Development serves /metrics on the app itself, for local debugging.
    /// </summary>
    public static void MapDevelopmentMetrics(this WebApplication app)
    {
        if (app.Environment.IsDevelopment()
            && app.Configuration.GetValue<ushort?>(MetricsPortConfigurationKey) is null)
        {
            app.MapMetrics();
        }
    }
}
