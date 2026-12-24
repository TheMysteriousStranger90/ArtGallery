using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using ArtGallery.IntegrationTests.Infrastructure;
using FluentAssertions;

namespace ArtGallery.IntegrationTests;

[Collection(ApiCollectionDefinition.Name)]
public sealed class PaintingsTests(ArtGalleryApiFactory factory)
{
    [Fact]
    public async Task GetPainting_WithUnknownId_ReturnsNotFoundProblem()
    {
        using var client = factory.CreateApiClient();

        using var response = await client.GetAsync($"/api/paintings/{Guid.NewGuid()}");

        await response.ShouldBeProblemAsync(HttpStatusCode.NotFound, "not-found");
    }

    [Fact]
    public async Task CreatePainting_WithoutTitle_ReturnsValidationProblem()
    {
        using var client = await CreateAdminClientAsync();

        using var response = await client.PostAsync("/api/paintings",
            PaintingForm(await GetSeededArtistIdAsync(), title: ""));

        var problem = await response.ShouldBeProblemAsync(HttpStatusCode.BadRequest, "validation-failed");
        problem.GetProperty("errors").EnumerateObject().Should().NotBeEmpty();
    }

    [Fact]
    public async Task DeletePainting_AfterCreating_RemovesPainting()
    {
        using var client = await CreateAdminClientAsync();
        using var created = await client.PostAsync("/api/paintings", PaintingForm(await GetSeededArtistIdAsync()));
        created.StatusCode.Should().Be(HttpStatusCode.Created);
        var id = (await created.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();

        using var response = await client.DeleteAsync($"/api/paintings/{id}");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        using var get = await client.GetAsync($"/api/paintings/{id}");
        get.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task UpdatePainting_WithUnknownId_ReturnsNotFoundProblem()
    {
        using var client = await CreateAdminClientAsync();
        var id = Guid.NewGuid();

        using var response = await client.PutAsync($"/api/paintings/{id}",
            PaintingForm(await GetSeededArtistIdAsync(), id: id));

        await response.ShouldBeProblemAsync(HttpStatusCode.NotFound, "not-found");
    }

    [Fact]
    public async Task UpdatePainting_WithIdMismatch_ReturnsBadRequestProblem()
    {
        using var client = await CreateAdminClientAsync();

        using var response = await client.PutAsync($"/api/paintings/{Guid.NewGuid()}",
            PaintingForm(await GetSeededArtistIdAsync(), id: Guid.NewGuid()));

        await response.ShouldBeProblemAsync(HttpStatusCode.BadRequest, "bad-request");
    }

    [Fact]
    public async Task DeletePainting_WithUnknownId_ReturnsNotFoundProblem()
    {
        using var client = await CreateAdminClientAsync();

        using var response = await client.DeleteAsync($"/api/paintings/{Guid.NewGuid()}");

        await response.ShouldBeProblemAsync(HttpStatusCode.NotFound, "not-found");
    }

    [Fact]
    public async Task AddPaintingToFavorites_WithUnknownPainting_ReturnsNotFoundProblem()
    {
        using var client = factory.CreateApiClient(await factory.GetAccessTokenAsync(TestUser.RegularUser));

        using var response = await client.PostAsync($"/api/paintings/paintings/{Guid.NewGuid()}", content: null);

        await response.ShouldBeProblemAsync(HttpStatusCode.NotFound, "not-found");
    }

    [Fact]
    public async Task RemovePaintingFromFavorites_WhenNotFavorite_ReturnsNotFoundProblem()
    {
        using var client = factory.CreateApiClient(await factory.GetAccessTokenAsync(TestUser.RegularUser));

        using var response = await client.DeleteAsync($"/api/paintings/paintings/{Guid.NewGuid()}");

        await response.ShouldBeProblemAsync(HttpStatusCode.NotFound, "not-found");
    }

    [Fact]
    public async Task GetPaintings_AfterCreateAndDelete_ReflectsEachChange()
    {
        using var client = await CreateAdminClientAsync();
        var title = $"Cache check {Guid.NewGuid():N}";
        var listUrl = $"/api/paintings?search={title}";
        (await CountPaintingsAsync(client, listUrl)).Should().Be(0); // this empty page is now cached

        using var created = await client.PostAsync("/api/paintings",
            PaintingForm(await GetSeededArtistIdAsync(), title: title));
        var id = (await created.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
        var countAfterCreate = await CountPaintingsAsync(client, listUrl);
        using var deleted = await client.DeleteAsync($"/api/paintings/{id}");
        var countAfterDelete = await CountPaintingsAsync(client, listUrl);

        countAfterCreate.Should().Be(1);
        countAfterDelete.Should().Be(0);
    }

    [Fact]
    public async Task GetPainting_AfterUpdate_ReturnsUpdatedPainting()
    {
        using var client = await CreateAdminClientAsync();
        var artistId = await GetSeededArtistIdAsync();
        using var created = await client.PostAsync("/api/paintings", PaintingForm(artistId));
        var id = (await created.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
        await client.GetFromJsonAsync<JsonElement>($"/api/paintings/{id}"); // caches the detail

        using var updated = await client.PutAsync($"/api/paintings/{id}",
            PaintingForm(artistId, id, title: "Updated Integration Painting"));
        var detail = await client.GetFromJsonAsync<JsonElement>($"/api/paintings/{id}");
        using var deleted = await client.DeleteAsync($"/api/paintings/{id}");

        updated.StatusCode.Should().Be(HttpStatusCode.OK);
        detail.GetProperty("title").GetString().Should().Be("Updated Integration Painting");
    }

    [Fact]
    public async Task GetPaintings_FilteredByTag_ReturnsOnlyPaintingsWithThatTag()
    {
        using var client = await CreateAdminClientAsync();
        var artistId = await GetSeededArtistIdAsync();
        var firstTag = await CreateTagAsync(client);
        var secondTag = await CreateTagAsync(client);
        var firstPainting = await CreatePaintingAsync(client, PaintingForm(artistId, tagIds: [firstTag]));
        var secondPainting = await CreatePaintingAsync(client, PaintingForm(artistId, tagIds: [secondTag]));

        var firstPage = await client.GetFromJsonAsync<JsonElement>($"/api/paintings?tagId={firstTag}");
        var secondPage = await client.GetFromJsonAsync<JsonElement>($"/api/paintings?tagId={secondTag}");
        await DeletePaintingsAsync(client, firstPainting, secondPainting);

        firstPage.GetProperty("count").GetInt32().Should().Be(1);
        Ids(firstPage).Should().Equal(firstPainting);
        Ids(secondPage).Should().Equal(secondPainting);
    }

    [Fact]
    public async Task UpdatePainting_WithOtherTags_ReplacesTheTags()
    {
        using var client = await CreateAdminClientAsync();
        var artistId = await GetSeededArtistIdAsync();
        var removed = await CreateTagAsync(client);
        var kept = await CreateTagAsync(client);
        var added = await CreateTagAsync(client);
        var id = await CreatePaintingAsync(client, PaintingForm(artistId, tagIds: [removed, kept]));

        using var updated = await client.PutAsync($"/api/paintings/{id}",
            PaintingForm(artistId, id, tagIds: [kept, added]));
        var afterUpdate = await GetTagIdsAsync(client, id);
        using var cleared = await client.PutAsync($"/api/paintings/{id}", PaintingForm(artistId, id));
        var afterClear = await GetTagIdsAsync(client, id);
        await DeletePaintingsAsync(client, id);

        updated.StatusCode.Should().Be(HttpStatusCode.OK);
        afterUpdate.Should().BeEquivalentTo([kept, added]);
        cleared.StatusCode.Should().Be(HttpStatusCode.OK);
        afterClear.Should().BeEmpty();
    }

    [Fact]
    public async Task SavePainting_WithTheSameTagTwice_AddsItOnce()
    {
        using var client = await CreateAdminClientAsync();
        var artistId = await GetSeededArtistIdAsync();
        var tag = await CreateTagAsync(client);

        using var created = await client.PostAsync("/api/paintings", PaintingForm(artistId, tagIds: [tag, tag]));
        created.StatusCode.Should().Be(HttpStatusCode.Created);
        var id = (await created.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
        using var updated = await client.PutAsync($"/api/paintings/{id}", PaintingForm(artistId, id, tagIds: [tag, tag]));
        var tags = await GetTagIdsAsync(client, id);
        await DeletePaintingsAsync(client, id);

        updated.StatusCode.Should().Be(HttpStatusCode.OK);
        tags.Should().Equal(tag);
    }

    [Fact]
    public async Task ChangingATag_WhenPaintingIsCached_ShowsOnThePainting()
    {
        using var client = await CreateAdminClientAsync();
        var tag = await CreateTagAsync(client);
        var id = await CreatePaintingAsync(client, PaintingForm(await GetSeededArtistIdAsync(), tagIds: [tag]));
        var newName = $"tag-{Guid.NewGuid():N}"[..20];
        await GetTagIdsAsync(client, id); // caches the detail
        await CountPaintingsAsync(client, $"/api/paintings?tagId={tag}"); // caches the list

        using var renamed = await client.PutAsJsonAsync($"/api/tags/{tag}", new { id = tag, name = newName });
        var afterRename = await client.GetFromJsonAsync<JsonElement>($"/api/paintings/{id}");
        using var deleted = await client.DeleteAsync($"/api/tags/{tag}");
        var afterDelete = await GetTagIdsAsync(client, id);
        var countAfterDelete = await CountPaintingsAsync(client, $"/api/paintings?tagId={tag}");
        await DeletePaintingsAsync(client, id);

        afterRename.GetProperty("tags")[0].GetProperty("name").GetString().Should().Be(newName);
        afterDelete.Should().BeEmpty();
        countAfterDelete.Should().Be(0);
    }

    [Fact]
    public async Task GetTimeline_ReturnsEveryPaintingFromTheOldest()
    {
        using var client = await CreateAdminClientAsync();
        var before = await client.GetFromJsonAsync<JsonElement>("/api/paintings/timeline"); // now cached
        var id = await CreatePaintingAsync(client, PaintingForm(await GetSeededArtistIdAsync()));

        var after = await client.GetFromJsonAsync<JsonElement>("/api/paintings/timeline");
        await DeletePaintingsAsync(client, id);

        after.GetArrayLength().Should().Be(before.GetArrayLength() + 1);
        after.EnumerateArray().Select(painting => painting.GetProperty("creationYear").GetInt32())
            .Should().BeInAscendingOrder();
        var added = after.EnumerateArray().Single(painting => painting.GetProperty("id").GetGuid() == id);
        added.GetProperty("title").GetString().Should().Be("Integration Painting");
        added.GetProperty("creationYear").GetInt32().Should().Be(1900);
        added.GetProperty("artistName").GetString().Should().NotBeNullOrWhiteSpace();
    }

    private static async Task<Guid> CreateTagAsync(HttpClient client)
    {
        using var response = await client.PostAsJsonAsync("/api/tags", new { name = $"tag-{Guid.NewGuid():N}"[..20] });
        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
    }

    private static async Task<Guid> CreatePaintingAsync(HttpClient client, MultipartFormDataContent form)
    {
        using var response = await client.PostAsync("/api/paintings", form);
        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
    }

    private static async Task DeletePaintingsAsync(HttpClient client, params Guid[] ids)
    {
        foreach (var id in ids)
        {
            using var response = await client.DeleteAsync($"/api/paintings/{id}");
        }
    }

    private static async Task<List<Guid>> GetTagIdsAsync(HttpClient client, Guid paintingId)
    {
        var painting = await client.GetFromJsonAsync<JsonElement>($"/api/paintings/{paintingId}");
        return painting.GetProperty("tags").EnumerateArray().Select(tag => tag.GetProperty("tagId").GetGuid()).ToList();
    }

    private static List<Guid> Ids(JsonElement page) =>
        page.GetProperty("data").EnumerateArray().Select(item => item.GetProperty("id").GetGuid()).ToList();

    private static async Task<int> CountPaintingsAsync(HttpClient client, string url)
    {
        var page = await client.GetFromJsonAsync<JsonElement>(url);
        return page.GetProperty("data").GetArrayLength();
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

    private static MultipartFormDataContent PaintingForm(Guid artistId, Guid? id = null,
        string title = "Integration Painting", IEnumerable<Guid>? tagIds = null)
    {
        var form = new MultipartFormDataContent
        {
            { new StringContent(title), "Title" },
            { new StringContent("Painted by the integration tests."), "Description" },
            { new StringContent("1900"), "CreationYear" },
            { new StringContent("Oil on canvas"), "Medium" },
            { new StringContent("50 x 40 cm"), "Dimensions" },
            { new StringContent("Oil"), "PaintType" },
            { new StringContent(artistId.ToString()), "ArtistId" }
        };

        if (id is not null)
        {
            form.Add(new StringContent(id.Value.ToString()), "Id");
        }

        foreach (var tagId in tagIds ?? [])
        {
            form.Add(new StringContent(tagId.ToString()), "TagIds");
        }

        return form;
    }
}
