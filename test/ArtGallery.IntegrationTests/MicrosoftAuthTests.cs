using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using ArtGallery.Application.Models.Authentication;
using ArtGallery.IntegrationTests.Infrastructure;
using FluentAssertions;

namespace ArtGallery.IntegrationTests;

[Collection(ApiCollectionDefinition.Name)]
public sealed class MicrosoftAuthTests(ArtGalleryApiFactory factory)
{
    [Fact]
    public async Task MicrosoftAuth_WithNewMicrosoftAccount_CreatesUserAndReturnsToken()
    {
        var accessToken = RegisterMicrosoftProfile("new.person@example.com");
        using var client = CreateClient();

        using var response = await PostMicrosoftAuthAsync(client, accessToken);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        body.GetProperty("token").GetString().Should().NotBeNullOrWhiteSpace();
        body.GetProperty("isNewUser").GetBoolean().Should().BeTrue();
        body.GetProperty("email").GetString().Should().Be("new.person@example.com");
    }

    [Fact]
    public async Task MicrosoftAuth_WithAlreadyLinkedMicrosoftAccount_SignsInSameUser()
    {
        var accessToken = RegisterMicrosoftProfile("returning.person@example.com");
        using var client = CreateClient();
        using var first = await PostMicrosoftAuthAsync(client, accessToken);
        var firstBody = await first.Content.ReadFromJsonAsync<JsonElement>();

        using var response = await PostMicrosoftAuthAsync(client, accessToken);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        body.GetProperty("isNewUser").GetBoolean().Should().BeFalse();
        body.GetProperty("id").GetString().Should().Be(firstBody.GetProperty("id").GetString());
    }

    [Fact]
    public async Task MicrosoftAuth_WithEmailOfExistingLocalAccount_ReturnsConflictWithoutSigningIn()
    {
        var accessToken = RegisterMicrosoftProfile(TestUser.RegularUser.Email);
        using var client = CreateClient();

        using var response = await PostMicrosoftAuthAsync(client, accessToken);

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await response.Content.ReadAsStringAsync()).Should().NotContain("token");
    }

    [Fact]
    public async Task MicrosoftAuth_WithTokenRejectedByMicrosoft_ReturnsUnauthorized()
    {
        using var client = CreateClient();

        using var response = await PostMicrosoftAuthAsync(client, "token-microsoft-does-not-know");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task MicrosoftAuth_WithUnsupportedProvider_ReturnsBadRequest()
    {
        var accessToken = RegisterMicrosoftProfile("other.provider@example.com");
        using var client = CreateClient();

        using var response = await client.PostAsJsonAsync("/api/account/microsoft-auth",
            new { provider = "Google", accessToken });

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    private string RegisterMicrosoftProfile(string email)
    {
        var accessToken = $"microsoft-token-{Guid.NewGuid():N}";
        factory.MicrosoftGraph.Register(accessToken,
            new ExternalUserInfo(Guid.NewGuid().ToString(), email, "Test", "Person"));
        return accessToken;
    }

    // Each test gets its own client IP, so the per-IP sign-in limit of other tests does not apply.
    private HttpClient CreateClient()
    {
        var client = factory.CreateApiClient();
        client.DefaultRequestHeaders.Add(TestClientIpStartupFilter.HeaderName,
            $"10.1.{Random.Shared.Next(0, 255)}.{Random.Shared.Next(1, 255)}");
        return client;
    }

    private static Task<HttpResponseMessage> PostMicrosoftAuthAsync(HttpClient client, string accessToken)
    {
        return client.PostAsJsonAsync("/api/account/microsoft-auth",
            new { provider = "Microsoft", accessToken });
    }
}
