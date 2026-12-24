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
        using var scrapeResponse = await GetWhenListeningAsync(scrapeClient, $"http://localhost:{metricsPort}/metrics");

        publicResponse.StatusCode.Should().Be(HttpStatusCode.NotFound);
        scrapeResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        (await scrapeResponse.Content.ReadAsStringAsync()).Should().Contain("# TYPE");
    }

    /// <summary>
    /// The metrics server starts in the background, so its port may open shortly after the app has started.
    /// Windows hides this by retrying refused connections; Linux refuses at once.
    /// </summary>
    private static async Task<HttpResponseMessage> GetWhenListeningAsync(HttpClient client, string url)
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        while (true)
        {
            try
            {
                return await client.GetAsync(url, timeout.Token);
            }
            catch (HttpRequestException ex) when (ex.HttpRequestError == HttpRequestError.ConnectionError
                                                  && !timeout.IsCancellationRequested)
            {
                await Task.Delay(TimeSpan.FromMilliseconds(50));
            }
        }
    }

    private static int GetFreeTcpPort()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        return ((IPEndPoint)listener.LocalEndpoint).Port;
    }
}
