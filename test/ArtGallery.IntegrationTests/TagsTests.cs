using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using ArtGallery.IntegrationTests.Infrastructure;
using FluentAssertions;

namespace ArtGallery.IntegrationTests;

[Collection(ApiCollectionDefinition.Name)]
public sealed class TagsTests(ArtGalleryApiFactory factory)
{
    [Fact]
    public async Task GetTag_WithUnknownId_ReturnsNotFoundProblem()
    {
        using var client = factory.CreateApiClient();

        using var response = await client.GetAsync($"/api/tags/{Guid.NewGuid()}");

        await response.ShouldBeProblemAsync(HttpStatusCode.NotFound, "not-found");
    }

    [Fact]
    public async Task CreateTag_WithEmptyName_ReturnsValidationProblem()
    {
        using var client = await CreateAdminClientAsync();

        using var response = await client.PostAsJsonAsync("/api/tags", new { name = "" });

        var problem = await response.ShouldBeProblemAsync(HttpStatusCode.BadRequest, "validation-failed");
        problem.GetProperty("errors").EnumerateObject().Should().NotBeEmpty();
    }

    [Fact]
    public async Task CreateTag_WithExistingName_ReturnsConflictProblem()
    {
        using var client = await CreateAdminClientAsync();
        var name = UniqueName();
        using var created = await client.PostAsJsonAsync("/api/tags", new { name });
        created.StatusCode.Should().Be(HttpStatusCode.Created);

        using var response = await client.PostAsJsonAsync("/api/tags", new { name });

        await response.ShouldBeProblemAsync(HttpStatusCode.Conflict, "tags.name-taken");
    }

    [Fact]
    public async Task UpdateTag_WithUnknownId_ReturnsNotFoundProblem()
    {
        using var client = await CreateAdminClientAsync();
        var id = Guid.NewGuid();

        using var response = await client.PutAsJsonAsync($"/api/tags/{id}", new { id, name = UniqueName() });

        await response.ShouldBeProblemAsync(HttpStatusCode.NotFound, "not-found");
    }

    [Fact]
    public async Task UpdateTag_WithIdMismatch_ReturnsBadRequestProblem()
    {
        using var client = await CreateAdminClientAsync();

        using var response = await client.PutAsJsonAsync($"/api/tags/{Guid.NewGuid()}",
            new { id = Guid.NewGuid(), name = UniqueName() });

        await response.ShouldBeProblemAsync(HttpStatusCode.BadRequest, "bad-request");
    }

    [Fact]
    public async Task DeleteTag_WithUnknownId_ReturnsNotFoundProblem()
    {
        using var client = await CreateAdminClientAsync();

        using var response = await client.DeleteAsync($"/api/tags/{Guid.NewGuid()}");

        await response.ShouldBeProblemAsync(HttpStatusCode.NotFound, "not-found");
    }

    [Fact]
    public async Task DeleteTag_AfterCreating_RemovesTag()
    {
        using var client = await CreateAdminClientAsync();
        using var created = await client.PostAsJsonAsync("/api/tags", new { name = UniqueName() });
        var id = (await created.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();

        using var response = await client.DeleteAsync($"/api/tags/{id}");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        using var get = await client.GetAsync($"/api/tags/{id}");
        get.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    private async Task<HttpClient> CreateAdminClientAsync()
    {
        return factory.CreateApiClient(await factory.GetAccessTokenAsync(TestUser.Administrator));
    }

    private static string UniqueName() => $"tag-{Guid.NewGuid():N}"[..20];
}
