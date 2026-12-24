using ArtGallery.ClientApp.Services;
using FluentAssertions;

namespace ArtGallery.ClientApp.Tests;

public sealed class CatalogServiceTests
{
    [Theory]
    [InlineData(0, 1)]
    [InlineData(50, 1)]
    [InlineData(51, 2)]
    [InlineData(120, 3)]
    public async Task GetPaintingsAsync_WithSeveralPages_ReturnsEveryPainting(int paintings, int expectedRequests)
    {
        var ids = Enumerable.Range(0, paintings).Select(_ => Guid.NewGuid()).ToList();
        using var handler = new PagedHandler(ids);
        using var http = new HttpClient(handler);

        var result = await new CatalogService(new Client("https://api.test/", http)).GetPaintingsAsync();

        result.Select(painting => painting.Id).Should().Equal(ids);
        handler.Requests.Should().Be(expectedRequests);
    }

    [Fact]
    public async Task GetArtistsAsync_WithSeveralPages_ReturnsEveryArtist()
    {
        var ids = Enumerable.Range(0, 70).Select(_ => Guid.NewGuid()).ToList();
        using var handler = new PagedHandler(ids);
        using var http = new HttpClient(handler);

        var result = await new CatalogService(new Client("https://api.test/", http)).GetArtistsAsync();

        result.Select(artist => artist.Id).Should().Equal(ids);
    }
}
