using System.Net;
using ArtGallery.ClientApp.Services;
using FluentAssertions;

namespace ArtGallery.ClientApp.Tests;

public sealed class TrashServiceTests
{
    [Fact]
    public async Task RestoreAsync_WhenTheApiRefuses_ThrowsWithTheReason()
    {
        const string body = """{"status":409,"detail":"Restore the artist first.","code":"trash.artist-deleted"}""";
        using var handler = new StubHandler(HttpStatusCode.Conflict, body);
        using var http = new HttpClient(handler);
        var service = new TrashService(new Client("https://api.test/", http));

        var restore = () => service.RestoreAsync(TrashType.Painting, Guid.NewGuid());

        var failure = await restore.Should().ThrowAsync<ApiException>();
        ApiErrors.Describe(failure.Which).Should().Be("Restore the artist first.");
    }
}
