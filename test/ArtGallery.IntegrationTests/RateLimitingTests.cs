using System.Net;
using System.Net.Http.Json;
using ArtGallery.IntegrationTests.Infrastructure;
using FluentAssertions;

namespace ArtGallery.IntegrationTests;

[Collection(ApiCollectionDefinition.Name)]
public sealed class RateLimitingTests(ArtGalleryApiFactory factory)
{
    // Matches the "authentication" policy in RateLimitingExtensions.
    private const int AuthenticationPermitLimit = 5;

    [Fact]
    public async Task Authenticate_AfterPermitLimitFromOneIp_ReturnsTooManyRequestsWithRetryAfter()
    {
        using var client = CreateClientFor("10.0.0.1");
        for (var attempt = 0; attempt < AuthenticationPermitLimit; attempt++)
        {
            using var allowed = await AuthenticateWithUnknownUserAsync(client);
            allowed.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        }

        using var response = await AuthenticateWithUnknownUserAsync(client);

        response.StatusCode.Should().Be(HttpStatusCode.TooManyRequests);
        response.Headers.RetryAfter.Should().NotBeNull();
        response.Headers.RetryAfter!.Delta.Should().BePositive();
    }

    [Fact]
    public async Task Authenticate_FromAnotherIp_IsNotLimitedByFirstIpsAttempts()
    {
        using var exhaustedClient = CreateClientFor("10.0.0.2");
        for (var attempt = 0; attempt <= AuthenticationPermitLimit; attempt++)
        {
            using var _ = await AuthenticateWithUnknownUserAsync(exhaustedClient);
        }

        using var otherClient = CreateClientFor("10.0.0.3");

        using var response = await AuthenticateWithUnknownUserAsync(otherClient);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    private HttpClient CreateClientFor(string clientIp)
    {
        var client = factory.CreateApiClient();
        client.DefaultRequestHeaders.Add(TestClientIpStartupFilter.HeaderName, clientIp);
        return client;
    }

    private static Task<HttpResponseMessage> AuthenticateWithUnknownUserAsync(HttpClient client)
    {
        return client.PostAsJsonAsync("/api/account/authenticate",
            new { email = "nobody@example.com", password = "Not-a-real-password-1!" });
    }
}
