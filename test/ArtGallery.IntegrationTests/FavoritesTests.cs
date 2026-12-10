using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using ArtGallery.IntegrationTests.Infrastructure;
using FluentAssertions;

namespace ArtGallery.IntegrationTests;

[Collection(ApiCollectionDefinition.Name)]
public sealed class FavoritesTests(ArtGalleryApiFactory factory)
{
    [Fact]
    public async Task AddPaintingToFavorites_WithoutToken_ReturnsUnauthorized()
    {
        var paintingId = await GetSeededIdAsync("/api/paintings", index: 0);
        using var client = factory.CreateApiClient();

        using var response = await client.PostAsync($"/api/paintings/paintings/{paintingId}", content: null);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task AddArtistToFavorites_WithoutToken_ReturnsUnauthorized()
    {
        var artistId = await GetSeededIdAsync("/api/artists", index: 0);
        using var client = factory.CreateApiClient();

        using var response = await client.PostAsync($"/api/artists/artists/{artistId}", content: null);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task AddPaintingToFavorites_WithUserToken_AddsPaintingToCallersFavorites()
    {
        var paintingId = await GetSeededIdAsync("/api/paintings", index: 0);
        using var client = factory.CreateApiClient(await factory.GetAccessTokenAsync(TestUser.RegularUser));

        using var response = await client.PostAsync($"/api/paintings/paintings/{paintingId}", content: null);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        (await GetFavoriteIdsAsync(client, "/api/paintings/paintings", "favoritePaintings"))
            .Should().Contain(paintingId);
    }

    [Fact]
    public async Task RemovePaintingFromFavorites_AfterAdding_RemovesPaintingFromCallersFavorites()
    {
        var paintingId = await GetSeededIdAsync("/api/paintings", index: 1);
        using var client = factory.CreateApiClient(await factory.GetAccessTokenAsync(TestUser.RegularUser));
        using var added = await client.PostAsync($"/api/paintings/paintings/{paintingId}", content: null);
        added.EnsureSuccessStatusCode();

        using var response = await client.DeleteAsync($"/api/paintings/paintings/{paintingId}");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        (await GetFavoriteIdsAsync(client, "/api/paintings/paintings", "favoritePaintings"))
            .Should().NotContain(paintingId);
    }

    [Fact]
    public async Task GetFavoritePaintings_ForAnotherUser_DoesNotIncludeCallersFavorites()
    {
        var paintingId = await GetSeededIdAsync("/api/paintings", index: 2);
        using var userClient = factory.CreateApiClient(await factory.GetAccessTokenAsync(TestUser.RegularUser));
        using var added = await userClient.PostAsync($"/api/paintings/paintings/{paintingId}", content: null);
        added.EnsureSuccessStatusCode();
        using var adminClient = factory.CreateApiClient(await factory.GetAccessTokenAsync(TestUser.Administrator));

        var adminFavorites = await GetFavoriteIdsAsync(adminClient, "/api/paintings/paintings", "favoritePaintings");

        adminFavorites.Should().NotContain(paintingId);
    }

    [Fact]
    public async Task AddArtistToFavorites_WithUserToken_AddsArtistToCallersFavorites()
    {
        var artistId = await GetSeededIdAsync("/api/artists", index: 0);
        using var client = factory.CreateApiClient(await factory.GetAccessTokenAsync(TestUser.RegularUser));

        using var response = await client.PostAsync($"/api/artists/artists/{artistId}", content: null);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        (await GetFavoriteIdsAsync(client, "/api/artists/artists", "favoriteArtists"))
            .Should().Contain(artistId);
    }

    private async Task<Guid> GetSeededIdAsync(string listUrl, int index)
    {
        using var client = factory.CreateApiClient();
        var page = await client.GetFromJsonAsync<JsonElement>($"{listUrl}?pageIndex=1&pageSize=10");

        return page.GetProperty("data")[index].GetProperty("id").GetGuid();
    }

    private static async Task<IReadOnlyList<Guid>> GetFavoriteIdsAsync(HttpClient client, string url, string property)
    {
        var favorites = await client.GetFromJsonAsync<JsonElement>(url);

        return favorites.GetProperty(property)
            .EnumerateArray()
            .Select(item => item.GetProperty("id").GetGuid())
            .ToList();
    }
}
