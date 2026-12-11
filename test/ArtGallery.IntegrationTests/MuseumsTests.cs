using System.Net;
using ArtGallery.IntegrationTests.Infrastructure;

namespace ArtGallery.IntegrationTests;

[Collection(ApiCollectionDefinition.Name)]
public sealed class MuseumsTests(ArtGalleryApiFactory factory)
{
    [Fact]
    public async Task GetMuseum_WithUnknownId_ReturnsNotFoundProblem()
    {
        using var client = factory.CreateApiClient();

        using var response = await client.GetAsync($"/api/museums/{Guid.NewGuid()}");

        await response.ShouldBeProblemAsync(HttpStatusCode.NotFound, "not-found");
    }
}
