using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using ArtGallery.IntegrationTests.Infrastructure;
using FluentAssertions;

namespace ArtGallery.IntegrationTests;

[Collection(ApiCollectionDefinition.Name)]
public sealed class ExhibitionsTests(ArtGalleryApiFactory factory)
{
    [Fact]
    public async Task GetExhibition_WithUnknownId_ReturnsNotFoundProblem()
    {
        using var client = factory.CreateApiClient();

        using var response = await client.GetAsync($"/api/exhibitions/{Guid.NewGuid()}");

        await response.ShouldBeProblemAsync(HttpStatusCode.NotFound, "not-found");
    }

    [Fact]
    public async Task CreateExhibition_WithSeveralInvalidFields_ReturnsAllValidationErrors()
    {
        using var client = await CreateAdminClientAsync();

        using var response = await client.PostAsJsonAsync("/api/exhibitions", new { });

        var problem = await response.ShouldBeProblemAsync(HttpStatusCode.BadRequest, "validation-failed");
        problem.GetProperty("errors").GetProperty("Validation").GetArrayLength().Should().BeGreaterThan(1);
    }

    [Fact]
    public async Task DeleteExhibition_AfterCreating_RemovesExhibition()
    {
        using var client = await CreateAdminClientAsync();
        var id = await CreateExhibitionAsync(client);

        using var response = await client.DeleteAsync($"/api/exhibitions/{id}");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        using var get = await client.GetAsync($"/api/exhibitions/{id}");
        get.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task UpdateExhibition_WithUnknownId_ReturnsNotFoundProblem()
    {
        using var client = await CreateAdminClientAsync();
        var id = Guid.NewGuid();

        using var response = await client.PutAsJsonAsync($"/api/exhibitions/{id}", ExhibitionBody(id));

        await response.ShouldBeProblemAsync(HttpStatusCode.NotFound, "not-found");
    }

    [Fact]
    public async Task UpdateExhibition_WithIdMismatch_ReturnsBadRequestProblem()
    {
        using var client = await CreateAdminClientAsync();

        using var response = await client.PutAsJsonAsync($"/api/exhibitions/{Guid.NewGuid()}",
            ExhibitionBody(Guid.NewGuid()));

        await response.ShouldBeProblemAsync(HttpStatusCode.BadRequest, "bad-request");
    }

    [Fact]
    public async Task DeleteExhibition_WithUnknownId_ReturnsNotFoundProblem()
    {
        using var client = await CreateAdminClientAsync();

        using var response = await client.DeleteAsync($"/api/exhibitions/{Guid.NewGuid()}");

        await response.ShouldBeProblemAsync(HttpStatusCode.NotFound, "not-found");
    }

    [Fact]
    public async Task AddPaintingToExhibition_WithUnknownExhibition_ReturnsNotFoundProblem()
    {
        using var client = await CreateAdminClientAsync();

        using var response = await client.PostAsync(
            $"/api/exhibitions/{Guid.NewGuid()}/paintings/{await GetSeededPaintingIdAsync()}", content: null);

        await response.ShouldBeProblemAsync(HttpStatusCode.NotFound, "not-found");
    }

    [Fact]
    public async Task RemovePaintingFromExhibition_WhenPaintingIsNotPartOfIt_ReturnsNotFoundProblemWithCode()
    {
        using var client = await CreateAdminClientAsync();
        var exhibitionId = await CreateExhibitionAsync(client);

        using var response = await client.DeleteAsync(
            $"/api/exhibitions/{exhibitionId}/paintings/{await GetSeededPaintingIdAsync()}");

        await response.ShouldBeProblemAsync(HttpStatusCode.NotFound, "exhibitions.painting-not-in-exhibition");
    }

    [Fact]
    public async Task UpdateExhibition_WithNewPaintingList_ReplacesItsPaintings()
    {
        using var client = await CreateAdminClientAsync();
        var paintingIds = await GetSeededPaintingIdsAsync(2);
        var id = await CreateExhibitionAsync(client);
        using var first = await client.PutAsJsonAsync($"/api/exhibitions/{id}", ExhibitionBody(id, paintingIds));

        using var second = await client.PutAsJsonAsync($"/api/exhibitions/{id}",
            ExhibitionBody(id, [paintingIds[1]]));

        var detail = await client.GetFromJsonAsync<JsonElement>($"/api/exhibitions/{id}");
        using var deleted = await client.DeleteAsync($"/api/exhibitions/{id}");
        first.StatusCode.Should().Be(HttpStatusCode.OK);
        second.StatusCode.Should().Be(HttpStatusCode.OK);
        detail.GetProperty("paintings").EnumerateArray()
            .Select(p => p.GetProperty("paintingId").GetGuid())
            .Should().Equal(paintingIds[1]);
    }

    [Fact]
    public async Task AddPaintingToExhibition_ShowsTheExhibitionInTheCachedPaintingDetail()
    {
        using var client = await CreateAdminClientAsync();
        var paintingId = await GetSeededPaintingIdAsync();
        var exhibitionId = await CreateExhibitionAsync(client);
        await client.GetFromJsonAsync<JsonElement>($"/api/paintings/{paintingId}"); // caches the detail

        using var added = await client.PostAsync($"/api/exhibitions/{exhibitionId}/paintings/{paintingId}",
            content: null);
        var detail = await client.GetFromJsonAsync<JsonElement>($"/api/paintings/{paintingId}");

        using var deleted = await client.DeleteAsync($"/api/exhibitions/{exhibitionId}");
        added.StatusCode.Should().Be(HttpStatusCode.OK);
        detail.GetProperty("exhibitions").EnumerateArray()
            .Select(e => e.GetProperty("id").GetGuid())
            .Should().Contain(exhibitionId);
    }

    private async Task<HttpClient> CreateAdminClientAsync()
    {
        return factory.CreateApiClient(await factory.GetAccessTokenAsync(TestUser.Administrator));
    }

    private static async Task<Guid> CreateExhibitionAsync(HttpClient client)
    {
        using var created = await client.PostAsJsonAsync("/api/exhibitions", ExhibitionBody(id: null));
        created.StatusCode.Should().Be(HttpStatusCode.Created);
        return (await created.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
    }

    private async Task<Guid[]> GetSeededPaintingIdsAsync(int count)
    {
        using var client = factory.CreateApiClient();
        var page = await client.GetFromJsonAsync<JsonElement>($"/api/paintings?pageIndex=1&pageSize={count}");
        return page.GetProperty("data").EnumerateArray().Select(p => p.GetProperty("id").GetGuid()).ToArray();
    }

    private async Task<Guid> GetSeededPaintingIdAsync()
    {
        using var client = factory.CreateApiClient();
        var page = await client.GetFromJsonAsync<JsonElement>("/api/paintings?pageIndex=1&pageSize=1");
        return page.GetProperty("data")[0].GetProperty("id").GetGuid();
    }

    private static object ExhibitionBody(Guid? id, Guid[]? paintingIds = null)
    {
        return new
        {
            id,
            title = "Integration Exhibition",
            description = "Created by the integration tests.",
            startDate = new DateTime(2030, 1, 1, 0, 0, 0, DateTimeKind.Utc),
            endDate = new DateTime(2030, 2, 1, 0, 0, 0, DateTimeKind.Utc),
            externalVenueAddress = "1 Test Street",
            paintingIds = paintingIds ?? []
        };
    }
}
