using System.Globalization;
using System.Net;
using System.Net.Sockets;
using ArtGallery.IntegrationTests.Infrastructure;
using ArtGallery.WebAPI.Extensions;
using FluentAssertions;

namespace ArtGallery.IntegrationTests;

/// <summary>
/// Prometheus scrapes /metrics on its own port (<c>Metrics:Port</c>); the public port does not serve it.
/// </summary>
[Collection(ApiCollectionDefinition.Name)]
public sealed class MetricsTests(ArtGalleryApiFactory factory)
{
    [Fact]
    public async Task Metrics_WithMetricsPort_AreServedOnThatPortOnly()
    {
        var metricsPort = GetFreeTcpPort();
        await using var app = factory.WithWebHostBuilder(builder =>
            builder.UseSetting(MonitoringExtensions.MetricsPortConfigurationKey,
                metricsPort.ToString(CultureInfo.InvariantCulture)));
        using var apiClient = app.CreateClient();
        using var scrapeClient = new HttpClient();

        using var publicResponse = await apiClient.GetAsync("/metrics");
        using var scrapeResponse = await scrapeClient.GetAsync($"http://localhost:{metricsPort}/metrics");

        publicResponse.StatusCode.Should().Be(HttpStatusCode.NotFound);
        scrapeResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        (await scrapeResponse.Content.ReadAsStringAsync()).Should().Contain("# TYPE");
    }

    private static int GetFreeTcpPort()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        return ((IPEndPoint)listener.LocalEndpoint).Port;
    }
}
