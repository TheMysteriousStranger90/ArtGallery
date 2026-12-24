using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using ArtGallery.IntegrationTests.Infrastructure;
using FluentAssertions;

namespace ArtGallery.IntegrationTests;

/// <summary>Administrators see what was deleted and bring it back with everything that belonged to it.</summary>
[Collection(ApiCollectionDefinition.Name)]
public sealed class TrashTests(ArtGalleryApiFactory factory)
{
    [Fact]
    public async Task RestorePainting_BringsItBackWithTagsExhibitionsAndFavorites()
    {
        using var admin = await CreateAdminClientAsync();
        using var user = factory.CreateApiClient(await factory.GetAccessTokenAsync(TestUser.RegularUser));
        var tag = await CreateTagAsync(admin);
        var painting = await CreatePaintingAsync(admin, await CreateArtistAsync(admin), tag);
        var exhibition = await CreateExhibitionAsync(admin, painting);
        using var favorite = await user.PostAsync($"/api/paintings/paintings/{painting}", null);
        await DeleteAsync(admin, "paintings", painting);
        var deleted = await FindInTrashAsync(admin, "Painting", painting);

        using var response = await RestoreAsync(admin, "Painting", painting);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        deleted!.Value.GetProperty("name").GetString().Should().Be("Trash Painting");
        deleted.Value.GetProperty("deletedAt").GetDateTimeOffset().Should()
            .BeCloseTo(DateTimeOffset.UtcNow, TimeSpan.FromMinutes(5));
        (await FindInTrashAsync(admin, "Painting", painting)).Should().BeNull();
        var detail = await admin.GetFromJsonAsync<JsonElement>($"/api/paintings/{painting}");
        Ids(detail.GetProperty("tags"), "tagId").Should().Equal(tag);
        Ids(detail.GetProperty("exhibitions")).Should().Equal(exhibition);
        var favorites = await user.GetFromJsonAsync<JsonElement>("/api/paintings/paintings");
        Ids(favorites.GetProperty("favoritePaintings")).Should().Contain(painting);
    }

    [Fact]
    public async Task RestoreArtist_BringsBackOnlyThePaintingsDeletedWithTheArtist()
    {
        using var admin = await CreateAdminClientAsync();
        var artist = await CreateArtistAsync(admin);
        var deletedBefore = await CreatePaintingAsync(admin, artist);
        Guid[] deletedWithArtist = [await CreatePaintingAsync(admin, artist), await CreatePaintingAsync(admin, artist)];
        await DeleteAsync(admin, "paintings", deletedBefore);
        await DeleteAsync(admin, "artists", artist);
        var deleted = await FindInTrashAsync(admin, "Artist", artist);

        using var response = await RestoreAsync(admin, "Artist", artist);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        deleted!.Value.GetProperty("paintingsCount").GetInt32().Should().Be(2);
        (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("paintingsCount").GetInt32().Should().Be(2);
        var detail = await admin.GetFromJsonAsync<JsonElement>($"/api/artists/{artist}");
        Ids(detail.GetProperty("paintings")).Should().BeEquivalentTo(deletedWithArtist);
        (await FindInTrashAsync(admin, "Painting", deletedBefore)).Should().NotBeNull();
        using var restoredLater = await RestoreAsync(admin, "Painting", deletedBefore);
        restoredLater.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task RestorePainting_WhileItsArtistIsDeleted_ReturnsConflict()
    {
        using var admin = await CreateAdminClientAsync();
        var artist = await CreateArtistAsync(admin);
        var painting = await CreatePaintingAsync(admin, artist);
        await DeleteAsync(admin, "artists", artist);
        var deleted = await FindInTrashAsync(admin, "Painting", painting);

        using var response = await RestoreAsync(admin, "Painting", painting);

        await response.ShouldBeProblemAsync(HttpStatusCode.Conflict, "trash.artist-deleted");
        deleted!.Value.GetProperty("isArtistDeleted").GetBoolean().Should().BeTrue();
        (await FindInTrashAsync(admin, "Painting", painting)).Should().NotBeNull();
    }

    [Fact]
    public async Task RestoreTag_WhenPaintingIsCached_ShowsOnThePaintingAgain()
    {
        using var admin = await CreateAdminClientAsync();
        var tag = await CreateTagAsync(admin);
        var painting = await CreatePaintingAsync(admin, await CreateArtistAsync(admin), tag);
        await DeleteAsync(admin, "tags", tag);
        var withoutTag = await admin.GetFromJsonAsync<JsonElement>($"/api/paintings/{painting}"); // cached

        using var response = await RestoreAsync(admin, "Tag", tag);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        Ids(withoutTag.GetProperty("tags"), "tagId").Should().BeEmpty();
        var withTag = await admin.GetFromJsonAsync<JsonElement>($"/api/paintings/{painting}");
        Ids(withTag.GetProperty("tags"), "tagId").Should().Equal(tag);
    }

    [Fact]
    public async Task RestoreTag_WhenTheNameIsTaken_ReturnsConflict()
    {
        using var admin = await CreateAdminClientAsync();
        var name = $"trash-{Guid.NewGuid():N}"[..20];
        var tag = await CreateTagAsync(admin, name);
        await DeleteAsync(admin, "tags", tag);
        await CreateTagAsync(admin, name);

        using var response = await RestoreAsync(admin, "Tag", tag);

        await response.ShouldBeProblemAsync(HttpStatusCode.Conflict, "tags.name-taken");
    }

    [Fact]
    public async Task RestoreExhibition_BringsItBackWithItsPaintings()
    {
        using var admin = await CreateAdminClientAsync();
        var painting = await CreatePaintingAsync(admin, await CreateArtistAsync(admin));
        var exhibition = await CreateExhibitionAsync(admin, painting);
        await DeleteAsync(admin, "exhibitions", exhibition);
        var deleted = await FindInTrashAsync(admin, "Exhibition", exhibition);

        using var response = await RestoreAsync(admin, "Exhibition", exhibition);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        deleted!.Value.GetProperty("startDate").GetString().Should().StartWith("2030-01-01");
        var detail = await admin.GetFromJsonAsync<JsonElement>($"/api/exhibitions/{exhibition}");
        Ids(detail.GetProperty("paintings"), "paintingId").Should().Equal(painting);
    }

    [Fact]
    public async Task GetTrash_InPages_ListsTheLastDeletedFirst()
    {
        using var admin = await CreateAdminClientAsync();
        var (first, second) = (await CreateTagAsync(admin), await CreateTagAsync(admin));
        await DeleteAsync(admin, "tags", first);
        await DeleteAsync(admin, "tags", second);

        var firstPage = await admin.GetFromJsonAsync<JsonElement>("/api/trash?type=Tag&pageIndex=1&pageSize=1");
        var secondPage = await admin.GetFromJsonAsync<JsonElement>("/api/trash?type=Tag&pageIndex=2&pageSize=1");

        firstPage.GetProperty("count").GetInt32().Should().BeGreaterThanOrEqualTo(2);
        Ids(firstPage.GetProperty("data")).Should().Equal(second);
        Ids(secondPage.GetProperty("data")).Should().Equal(first);
    }

    [Theory]
    [InlineData("Artist")]
    [InlineData("Painting")]
    [InlineData("Exhibition")]
    [InlineData("Tag")]
    public async Task Restore_WithUnknownId_ReturnsNotFoundProblem(string type)
    {
        using var admin = await CreateAdminClientAsync();

        using var response = await RestoreAsync(admin, type, Guid.NewGuid());

        await response.ShouldBeProblemAsync(HttpStatusCode.NotFound, "not-found");
    }

    [Fact]
    public async Task Restore_WhenNotDeleted_ReturnsNotFoundProblem()
    {
        using var admin = await CreateAdminClientAsync();
        var tag = await CreateTagAsync(admin);

        using var response = await RestoreAsync(admin, "Tag", tag);

        await response.ShouldBeProblemAsync(HttpStatusCode.NotFound, "not-found");
    }

    [Fact]
    public async Task GetTrash_WithUnknownType_ReturnsValidationProblem()
    {
        using var admin = await CreateAdminClientAsync();

        using var response = await admin.GetAsync("/api/trash?type=Museum");

        await response.ShouldBeProblemAsync(HttpStatusCode.BadRequest, "validation-failed");
    }

    [Fact]
    public async Task Trash_WithoutAdministratorRole_IsClosed()
    {
        using var guest = factory.CreateApiClient();
        using var user = factory.CreateApiClient(await factory.GetAccessTokenAsync(TestUser.RegularUser));

        using var guestList = await guest.GetAsync("/api/trash?type=Tag");
        using var guestRestore = await RestoreAsync(guest, "Tag", Guid.NewGuid());
        using var userList = await user.GetAsync("/api/trash?type=Tag");
        using var userRestore = await RestoreAsync(user, "Tag", Guid.NewGuid());

        guestList.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        guestRestore.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        userList.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        userRestore.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    private async Task<HttpClient> CreateAdminClientAsync() =>
        factory.CreateApiClient(await factory.GetAccessTokenAsync(TestUser.Administrator));

    private static async Task<JsonElement?> FindInTrashAsync(HttpClient admin, string type, Guid id)
    {
        var page = await admin.GetFromJsonAsync<JsonElement>($"/api/trash?type={type}&pageSize=50");
        var item = page.GetProperty("data").EnumerateArray()
            .FirstOrDefault(item => item.GetProperty("id").GetGuid() == id);
        return item.ValueKind == JsonValueKind.Undefined ? null : item;
    }

    private static Task<HttpResponseMessage> RestoreAsync(HttpClient client, string type, Guid id) =>
        client.PostAsync($"/api/trash/{type}/{id}/restore", content: null);

    private static async Task DeleteAsync(HttpClient admin, string area, Guid id)
    {
        using var response = await admin.DeleteAsync($"/api/{area}/{id}");
        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    private static List<Guid> Ids(JsonElement items, string name = "id") =>
        items.EnumerateArray().Select(item => item.GetProperty(name).GetGuid()).ToList();

    private static async Task<Guid> CreateTagAsync(HttpClient admin, string? name = null)
    {
        using var response = await admin.PostAsJsonAsync("/api/tags",
            new { name = name ?? $"trash-{Guid.NewGuid():N}"[..20] });
        return await ReadIdAsync(response);
    }

    private static async Task<Guid> CreateArtistAsync(HttpClient admin)
    {
        using var form = new MultipartFormDataContent
        {
            { new StringContent("Trash"), "FirstName" },
            { new StringContent("Artist"), "LastName" }
        };
        using var response = await admin.PostAsync("/api/artists", form);
        return await ReadIdAsync(response);
    }

    private static async Task<Guid> CreatePaintingAsync(HttpClient admin, Guid artist, Guid? tag = null)
    {
        using var form = new MultipartFormDataContent
        {
            { new StringContent("Trash Painting"), "Title" },
            { new StringContent("Painted by the trash tests."), "Description" },
            { new StringContent("1900"), "CreationYear" },
            { new StringContent("Oil on canvas"), "Medium" },
            { new StringContent("Oil"), "PaintType" },
            { new StringContent(artist.ToString()), "ArtistId" }
        };
        if (tag is not null)
        {
            form.Add(new StringContent(tag.Value.ToString()), "TagIds");
        }

        using var response = await admin.PostAsync("/api/paintings", form);
        return await ReadIdAsync(response);
    }

    private static async Task<Guid> CreateExhibitionAsync(HttpClient admin, Guid painting)
    {
        using var response = await admin.PostAsJsonAsync("/api/exhibitions", new
        {
            title = "Trash Exhibition",
            description = "Created by the trash tests.",
            startDate = new DateTime(2030, 1, 1, 0, 0, 0, DateTimeKind.Utc),
            endDate = new DateTime(2030, 2, 1, 0, 0, 0, DateTimeKind.Utc),
            externalVenueAddress = "1 Test Street"
        });
        var id = await ReadIdAsync(response);
        using var linked = await admin.PostAsync($"/api/exhibitions/{id}/paintings/{painting}", null);
        linked.StatusCode.Should().Be(HttpStatusCode.OK);
        return id;
    }

    private static async Task<Guid> ReadIdAsync(HttpResponseMessage response)
    {
        response.StatusCode.Should().Be(HttpStatusCode.Created);
        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
    }
}
