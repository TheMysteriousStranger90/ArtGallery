using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using ArtGallery.IntegrationTests.Infrastructure;
using FluentAssertions;

namespace ArtGallery.IntegrationTests;

[Collection(ApiCollectionDefinition.Name)]
public sealed class SmokeTests(ArtGalleryApiFactory factory)
{
    [Fact]
    public async Task GetHealth_WhenApiIsRunning_ReturnsOk()
    {
        using var client = factory.CreateApiClient();

        using var response = await client.GetAsync("/health");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task GetPaintings_WithSeededDatabase_ReturnsFirstPageOfPaintings()
    {
        using var client = factory.CreateApiClient();

        using var response = await client.GetAsync("/api/paintings?pageIndex=1&pageSize=5");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var page = await response.Content.ReadFromJsonAsync<JsonElement>();
        page.GetProperty("pageIndex").GetInt32().Should().Be(1);
        page.GetProperty("count").GetInt32().Should().BePositive();
        page.GetProperty("data").GetArrayLength().Should().Be(5);
    }

    [Fact]
    public async Task Authenticate_WithSeededAdministratorCredentials_ReturnsToken()
    {
        using var client = factory.CreateApiClient();

        using var response = await client.PostAsJsonAsync("/api/account/authenticate",
            new { email = TestUser.Administrator.Email, password = TestUser.Administrator.Password });

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        body.GetProperty("token").GetString().Should().NotBeNullOrWhiteSpace();
    }

    [Fact]
    public async Task Authenticate_WithWrongPassword_ReturnsUnauthorized()
    {
        using var client = factory.CreateApiClient();

        using var response = await client.PostAsJsonAsync("/api/account/authenticate",
            new { email = TestUser.Administrator.Email, password = "Wrong-password-1!" });

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task GetUsers_WithoutToken_ReturnsUnauthorized()
    {
        using var client = factory.CreateApiClient();

        using var response = await client.GetAsync("/api/users");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task GetUsers_WithRegularUserToken_ReturnsForbidden()
    {
        var token = await factory.GetAccessTokenAsync(TestUser.RegularUser);
        using var client = factory.CreateApiClient(token);

        using var response = await client.GetAsync("/api/users");

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task GetUsers_WithAdministratorToken_ReturnsSeededUsers()
    {
        var token = await factory.GetAccessTokenAsync(TestUser.Administrator);
        using var client = factory.CreateApiClient(token);

        using var response = await client.GetAsync("/api/users");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var users = await response.Content.ReadFromJsonAsync<JsonElement>();
        users.GetArrayLength().Should().BeGreaterThanOrEqualTo(2);
    }
}
