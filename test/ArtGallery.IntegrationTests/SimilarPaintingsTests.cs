using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using ArtGallery.IntegrationTests.Infrastructure;
using FluentAssertions;

namespace ArtGallery.IntegrationTests;

/// <summary>Similar paintings: the same artist first, then the same genre, closest in time first.</summary>
[Collection(ApiCollectionDefinition.Name)]
public sealed class SimilarPaintingsTests(ArtGalleryApiFactory factory)
{
    // Seeded genres
    private const string Portrait = "cc6aeae0-5c40-4085-8993-7d7b5db21207";
    private const string Seascape = "cc6aeae0-5c40-4085-8993-7d7b5db21113";

    [Fact]
    public async Task GetSimilar_WithSameArtistAndSameGenre_ReturnsTheArtistsWorksFirst()
    {
        using var client = await CreateAdminClientAsync();
        var (artist, otherArtist) = (await CreateArtistAsync(client), await CreateArtistAsync(client));
        var painting = await CreatePaintingAsync(client, artist, Portrait, year: 1900);
        var distant = await CreatePaintingAsync(client, artist, genre: null, year: 1850);
        var close = await CreatePaintingAsync(client, artist, Seascape, year: 1905);
        var sameGenre = await CreatePaintingAsync(client, otherArtist, Portrait, year: 1900);
        var unrelated = await CreatePaintingAsync(client, otherArtist, Seascape, year: 1900);

        var similar = await GetSimilarAsync(client, painting);
        await DeletePaintingsAsync(client, painting, distant, close, sameGenre, unrelated);

        similar.Take(3).Should().Equal(close, distant, sameGenre);
        similar.Should().NotContain([painting, unrelated]);
    }

    [Fact]
    public async Task GetSimilar_WithoutGenre_DoesNotMatchOtherPaintingsWithoutGenre()
    {
        using var client = await CreateAdminClientAsync();
        var painting = await CreatePaintingAsync(client, await CreateArtistAsync(client), genre: null, year: 1900);
        var other = await CreatePaintingAsync(client, await CreateArtistAsync(client), genre: null, year: 1900);

        var similar = await GetSimilarAsync(client, painting);
        await DeletePaintingsAsync(client, painting, other);

        similar.Should().BeEmpty();
    }

    [Fact]
    public async Task GetSimilar_WithManyMatches_ReturnsSixAndFollowsDeletions()
    {
        using var client = await CreateAdminClientAsync();
        var artist = await CreateArtistAsync(client);
        var ids = new List<Guid>();
        for (var year = 1900; year < 1908; year++)
        {
            ids.Add(await CreatePaintingAsync(client, artist, genre: null, year));
        }

        var before = await GetSimilarAsync(client, ids[0]);
        await DeletePaintingsAsync(client, ids[1]);
        var after = await GetSimilarAsync(client, ids[0]);
        await DeletePaintingsAsync(client, [.. ids.Where(id => id != ids[1])]);

        before.Should().Equal(ids[1..7]);
        after.Should().Equal(ids[2..8]);
    }

    [Fact]
    public async Task GetSimilar_WithUnknownPainting_ReturnsNotFoundProblem()
    {
        using var client = factory.CreateApiClient();

        using var response = await client.GetAsync($"/api/paintings/{Guid.NewGuid()}/similar");

        await response.ShouldBeProblemAsync(HttpStatusCode.NotFound, "not-found");
    }

    private async Task<HttpClient> CreateAdminClientAsync() =>
        factory.CreateApiClient(await factory.GetAccessTokenAsync(TestUser.Administrator));

    private static async Task<List<Guid>> GetSimilarAsync(HttpClient client, Guid id)
    {
        var similar = await client.GetFromJsonAsync<JsonElement>($"/api/paintings/{id}/similar");
        return similar.EnumerateArray().Select(painting => painting.GetProperty("id").GetGuid()).ToList();
    }

    private static Task<Guid> CreateArtistAsync(HttpClient client) => CreateAsync(client, "/api/artists", new()
    {
        ["FirstName"] = "Similar",
        ["LastName"] = $"Artist {Guid.NewGuid():N}"
    });

    private static Task<Guid> CreatePaintingAsync(HttpClient client, Guid artist, string? genre, int year)
    {
        var fields = new Dictionary<string, string>
        {
            ["Title"] = $"Similar {year}",
            ["Description"] = "Painted by the integration tests.",
            ["CreationYear"] = $"{year}",
            ["Medium"] = "Oil on canvas",
            ["PaintType"] = "Oil",
            ["ArtistId"] = artist.ToString()
        };
        if (genre is not null)
        {
            fields["GenreId"] = genre;
        }

        return CreateAsync(client, "/api/paintings", fields);
    }

    private static async Task<Guid> CreateAsync(HttpClient client, string url, Dictionary<string, string> fields)
    {
        using var form = new MultipartFormDataContent();
        foreach (var (name, value) in fields)
        {
            form.Add(new StringContent(value), name);
        }

        using var response = await client.PostAsync(url, form);
        response.StatusCode.Should().Be(HttpStatusCode.Created);
        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
    }

    private static async Task DeletePaintingsAsync(HttpClient client, params Guid[] ids)
    {
        foreach (var id in ids)
        {
            using var response = await client.DeleteAsync($"/api/paintings/{id}");
        }
    }
}
