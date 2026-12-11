using System.Net;
using ArtGallery.IntegrationTests.Infrastructure;
using FluentAssertions;

namespace ArtGallery.IntegrationTests;

[Collection(ApiCollectionDefinition.Name)]
public sealed class CorsTests(ArtGalleryApiFactory factory)
{
    [Fact]
    public async Task Preflight_FromConfiguredOrigin_AllowsThatOrigin()
    {
        using var client = factory.CreateApiClient();

        using var response = await client.SendAsync(CreatePreflight(ArtGalleryApiFactory.AllowedCorsOrigin));

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        response.Headers.GetValues("Access-Control-Allow-Origin")
            .Should().ContainSingle().Which.Should().Be(ArtGalleryApiFactory.AllowedCorsOrigin);
    }

    [Fact]
    public async Task Preflight_FromUnknownOrigin_DoesNotAllowIt()
    {
        using var client = factory.CreateApiClient();

        using var response = await client.SendAsync(CreatePreflight("https://evil.test"));

        response.Headers.Contains("Access-Control-Allow-Origin").Should().BeFalse();
    }

    private static HttpRequestMessage CreatePreflight(string origin)
    {
        var request = new HttpRequestMessage(HttpMethod.Options, "/api/paintings");
        request.Headers.Add("Origin", origin);
        request.Headers.Add("Access-Control-Request-Method", "GET");
        return request;
    }
}
