using System.Net.Http.Json;
using System.Text.Json;
using ArtGallery.IntegrationTests.Infrastructure;
using FluentAssertions;

namespace ArtGallery.IntegrationTests;

[Collection(ApiCollectionDefinition.Name)]
public sealed class GenresTests(ArtGalleryApiFactory factory)
{
    [Fact]
    public async Task GetGenres_WithoutSigningIn_ReturnsEveryGenreByName()
    {
        using var client = factory.CreateApiClient();

        var genres = await client.GetFromJsonAsync<JsonElement>("/api/genres");

        var names = genres.EnumerateArray().Select(genre => genre.GetProperty("name").GetString()).ToList();
        names.Should().HaveCount(7).And.Contain("Seascape").And.BeInAscendingOrder();
    }
}
