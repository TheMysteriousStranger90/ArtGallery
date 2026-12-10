using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using ArtGallery.IntegrationTests.Infrastructure;
using ArtGallery.Persistence.Context;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace ArtGallery.IntegrationTests;

/// <summary>
/// Deleting an artist, painting, exhibition or tag marks the row IsDeleted instead of removing it;
/// the API then hides it and everything that only points at it.
/// </summary>
[Collection(ApiCollectionDefinition.Name)]
public sealed class SoftDeleteTests(ArtGalleryApiFactory factory)
{
    [Fact]
    public async Task DeletePainting_KeepsTheRowMarkedAsDeleted()
    {
        using var admin = await CreateAdminClientAsync();
        var paintingId = await CreatePaintingAsync(admin, await GetSeededArtistIdAsync());

        using var deleted = await admin.DeleteAsync($"/api/paintings/{paintingId}");

        deleted.StatusCode.Should().Be(HttpStatusCode.OK);
        (await IsMarkedDeletedAsync(db => db.Paintings, paintingId)).Should().BeTrue();
        using var get = await admin.GetAsync($"/api/paintings/{paintingId}");
        get.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task DeletePainting_ThatIsAlreadyDeleted_ReturnsNotFound()
    {
        using var admin = await CreateAdminClientAsync();
        var paintingId = await CreatePaintingAsync(admin, await GetSeededArtistIdAsync());
        using var first = await admin.DeleteAsync($"/api/paintings/{paintingId}");

        using var second = await admin.DeleteAsync($"/api/paintings/{paintingId}");

        await second.ShouldBeProblemAsync(HttpStatusCode.NotFound, "not-found");
    }

    [Fact]
    public async Task DeletePainting_HidesItFromExhibitionsAndFavorites()
    {
        using var admin = await CreateAdminClientAsync();
        using var user = factory.CreateApiClient(await factory.GetAccessTokenAsync(TestUser.RegularUser));
        var paintingId = await CreatePaintingAsync(admin, await GetSeededArtistIdAsync());
        var exhibitionId = await CreateExhibitionAsync(admin);
        using var linked = await admin.PostAsync($"/api/exhibitions/{exhibitionId}/paintings/{paintingId}", null);
        using var favorite = await user.PostAsync($"/api/paintings/paintings/{paintingId}", null);

        using var deleted = await admin.DeleteAsync($"/api/paintings/{paintingId}");

        var exhibition = await admin.GetFromJsonAsync<JsonElement>($"/api/exhibitions/{exhibitionId}");
        var favorites = await user.GetFromJsonAsync<JsonElement>("/api/paintings/paintings");
        using var cleanup = await admin.DeleteAsync($"/api/exhibitions/{exhibitionId}");
        linked.StatusCode.Should().Be(HttpStatusCode.OK);
        favorite.StatusCode.Should().Be(HttpStatusCode.OK);
        deleted.StatusCode.Should().Be(HttpStatusCode.OK);
        exhibition.GetProperty("paintings").EnumerateArray()
            .Select(p => p.GetProperty("paintingId").GetGuid()).Should().NotContain(paintingId);
        favorites.GetProperty("favoritePaintings").EnumerateArray()
            .Select(p => p.GetProperty("id").GetGuid()).Should().NotContain(paintingId);
    }

    [Fact]
    public async Task DeleteArtist_AlsoDeletesTheArtistsPaintings()
    {
        using var admin = await CreateAdminClientAsync();
        using var createdArtist = await admin.PostAsync("/api/artists", new MultipartFormDataContent
        {
            { new StringContent("Soft"), "FirstName" },
            { new StringContent("Delete"), "LastName" },
            { new StringContent("Testland"), "Nationality" }
        });
        var artistId = (await createdArtist.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
        var paintingId = await CreatePaintingAsync(admin, artistId);

        using var deleted = await admin.DeleteAsync($"/api/artists/{artistId}");

        deleted.StatusCode.Should().Be(HttpStatusCode.OK);
        (await IsMarkedDeletedAsync(db => db.Artists, artistId)).Should().BeTrue();
        (await IsMarkedDeletedAsync(db => db.Paintings, paintingId)).Should().BeTrue();
        using var get = await admin.GetAsync($"/api/paintings/{paintingId}");
        get.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task DeleteExhibition_HidesItFromThePaintingDetail()
    {
        using var admin = await CreateAdminClientAsync();
        var paintingId = await CreatePaintingAsync(admin, await GetSeededArtistIdAsync());
        var exhibitionId = await CreateExhibitionAsync(admin);
        using var linked = await admin.PostAsync($"/api/exhibitions/{exhibitionId}/paintings/{paintingId}", null);

        using var deleted = await admin.DeleteAsync($"/api/exhibitions/{exhibitionId}");

        var painting = await admin.GetFromJsonAsync<JsonElement>($"/api/paintings/{paintingId}");
        using var cleanup = await admin.DeleteAsync($"/api/paintings/{paintingId}");
        deleted.StatusCode.Should().Be(HttpStatusCode.OK);
        (await IsMarkedDeletedAsync(db => db.Exhibitions, exhibitionId)).Should().BeTrue();
        painting.GetProperty("exhibitions").EnumerateArray()
            .Select(e => e.GetProperty("id").GetGuid()).Should().NotContain(exhibitionId);
    }

    [Fact]
    public async Task DeleteTag_KeepsTheRowAndFreesTheName()
    {
        using var admin = await CreateAdminClientAsync();
        var name = $"soft-{Guid.NewGuid():N}"[..20];
        using var created = await admin.PostAsJsonAsync("/api/tags", new { name });
        var tagId = (await created.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();

        using var deleted = await admin.DeleteAsync($"/api/tags/{tagId}");
        using var recreated = await admin.PostAsJsonAsync("/api/tags", new { name });

        deleted.StatusCode.Should().Be(HttpStatusCode.OK);
        (await IsMarkedDeletedAsync(db => db.Tags, tagId)).Should().BeTrue();
        recreated.StatusCode.Should().Be(HttpStatusCode.Created);
    }

    private async Task<bool> IsMarkedDeletedAsync<TEntity>(Func<ArtGalleryDbContext, DbSet<TEntity>> set, Guid id)
        where TEntity : Domain.Common.BaseEntity
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<ArtGalleryDbContext>();
        var row = await set(context).IgnoreQueryFilters().AsNoTracking().SingleOrDefaultAsync(e => e.Id == id);
        return row is { IsDeleted: true };
    }

    private async Task<HttpClient> CreateAdminClientAsync()
    {
        return factory.CreateApiClient(await factory.GetAccessTokenAsync(TestUser.Administrator));
    }

    private async Task<Guid> GetSeededArtistIdAsync()
    {
        using var client = factory.CreateApiClient();
        var page = await client.GetFromJsonAsync<JsonElement>("/api/artists?pageIndex=1&pageSize=1");
        return page.GetProperty("data")[0].GetProperty("id").GetGuid();
    }

    private static async Task<Guid> CreatePaintingAsync(HttpClient admin, Guid artistId)
    {
        using var created = await admin.PostAsync("/api/paintings", new MultipartFormDataContent
        {
            { new StringContent("Soft Delete Painting"), "Title" },
            { new StringContent("Painted by the soft delete tests."), "Description" },
            { new StringContent("1900"), "CreationYear" },
            { new StringContent("Oil on canvas"), "Medium" },
            { new StringContent("50 x 40 cm"), "Dimensions" },
            { new StringContent("Oil"), "PaintType" },
            { new StringContent(artistId.ToString()), "ArtistId" }
        });
        created.StatusCode.Should().Be(HttpStatusCode.Created);
        return (await created.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
    }

    private static async Task<Guid> CreateExhibitionAsync(HttpClient admin)
    {
        using var created = await admin.PostAsJsonAsync("/api/exhibitions", new
        {
            title = "Soft Delete Exhibition",
            description = "Created by the soft delete tests.",
            startDate = new DateTime(2030, 1, 1, 0, 0, 0, DateTimeKind.Utc),
            endDate = new DateTime(2030, 2, 1, 0, 0, 0, DateTimeKind.Utc),
            externalVenueAddress = "1 Test Street"
        });
        created.StatusCode.Should().Be(HttpStatusCode.Created);
        return (await created.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
    }
}
