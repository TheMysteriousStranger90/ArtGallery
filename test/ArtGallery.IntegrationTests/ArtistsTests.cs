using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using ArtGallery.IntegrationTests.Infrastructure;
using FluentAssertions;

namespace ArtGallery.IntegrationTests;

[Collection(ApiCollectionDefinition.Name)]
public sealed class ArtistsTests(ArtGalleryApiFactory factory)
{
    [Fact]
    public async Task GetArtist_WithUnknownId_ReturnsNotFoundProblem()
    {
        using var client = factory.CreateApiClient();

        using var response = await client.GetAsync($"/api/artists/{Guid.NewGuid()}");

        await response.ShouldBeProblemAsync(HttpStatusCode.NotFound, "not-found");
    }

    [Fact]
    public async Task CreateArtist_WithoutNames_ReturnsValidationProblem()
    {
        using var client = await CreateAdminClientAsync();

        using var response = await client.PostAsync("/api/artists", ArtistForm(firstName: "", lastName: ""));

        var problem = await response.ShouldBeProblemAsync(HttpStatusCode.BadRequest, "validation-failed");
        problem.GetProperty("errors").EnumerateObject().Should().NotBeEmpty();
    }

    [Fact]
    public async Task DeleteArtist_AfterCreating_RemovesArtist()
    {
        using var client = await CreateAdminClientAsync();
        using var created = await client.PostAsync("/api/artists", ArtistForm());
        created.StatusCode.Should().Be(HttpStatusCode.Created);
        var id = (await created.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();

        using var response = await client.DeleteAsync($"/api/artists/{id}");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        using var get = await client.GetAsync($"/api/artists/{id}");
        get.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task UpdateArtist_WithUnknownId_ReturnsNotFoundProblem()
    {
        using var client = await CreateAdminClientAsync();
        var id = Guid.NewGuid();

        using var response = await client.PutAsync($"/api/artists/{id}", ArtistForm(id: id));

        await response.ShouldBeProblemAsync(HttpStatusCode.NotFound, "not-found");
    }

    [Fact]
    public async Task UpdateArtist_WithIdMismatch_ReturnsBadRequestProblem()
    {
        using var client = await CreateAdminClientAsync();

        using var response = await client.PutAsync($"/api/artists/{Guid.NewGuid()}", ArtistForm(id: Guid.NewGuid()));

        await response.ShouldBeProblemAsync(HttpStatusCode.BadRequest, "bad-request");
    }

    [Fact]
    public async Task DeleteArtist_WithUnknownId_ReturnsNotFoundProblem()
    {
        using var client = await CreateAdminClientAsync();

        using var response = await client.DeleteAsync($"/api/artists/{Guid.NewGuid()}");

        await response.ShouldBeProblemAsync(HttpStatusCode.NotFound, "not-found");
    }

    [Fact]
    public async Task RemoveArtistFromFavorites_WhenNotFavorite_ReturnsNotFoundProblem()
    {
        using var client = factory.CreateApiClient(await factory.GetAccessTokenAsync(TestUser.RegularUser));

        using var response = await client.DeleteAsync($"/api/artists/artists/{Guid.NewGuid()}");

        await response.ShouldBeProblemAsync(HttpStatusCode.NotFound, "not-found");
    }

    private async Task<HttpClient> CreateAdminClientAsync()
    {
        return factory.CreateApiClient(await factory.GetAccessTokenAsync(TestUser.Administrator));
    }

    private static MultipartFormDataContent ArtistForm(Guid? id = null, string firstName = "Integration",
        string lastName = "Artist")
    {
        var form = new MultipartFormDataContent
        {
            { new StringContent(firstName), "FirstName" },
            { new StringContent(lastName), "LastName" },
            { new StringContent("Testland"), "Nationality" }
        };

        if (id is not null)
        {
            form.Add(new StringContent(id.Value.ToString()), "Id");
        }

        return form;
    }
}
