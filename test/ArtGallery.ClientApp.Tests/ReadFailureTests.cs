using System.Net;
using ArtGallery.ClientApp.Services;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;

namespace ArtGallery.ClientApp.Tests;

/// <summary>A failing API must not look like an empty gallery: only 404 means "there is no such record".</summary>
public sealed class ReadFailureTests
{
    [Fact]
    public async Task GetDetails_WhenNotFound_ReturnsNull()
    {
        using var handler = new StubHandler(HttpStatusCode.NotFound);
        using var http = new HttpClient(handler);
        var client = new Client("https://api.test/", http);

        (await Paintings(client).GetPaintingAsync(Guid.NewGuid())).Should().BeNull();
        (await Artists(client).GetArtistAsync(Guid.NewGuid())).Should().BeNull();
        (await Exhibitions(client).GetExhibitionByIdAsync(Guid.NewGuid())).Should().BeNull();
    }

    [Fact]
    public async Task Reads_WhenTheServerFails_Throw()
    {
        using var handler = new StubHandler(HttpStatusCode.InternalServerError);
        using var http = new HttpClient(handler);
        var client = new Client("https://api.test/", http);
        Func<Task>[] reads =
        [
            () => Paintings(client).GetPaintingsAsync(),
            () => Paintings(client).GetPaintingAsync(Guid.NewGuid()),
            () => Paintings(client).GetSimilarPaintingsAsync(Guid.NewGuid()),
            () => Paintings(client).GetTimelineAsync(),
            () => Artists(client).GetArtistsAsync(),
            () => Artists(client).GetArtistAsync(Guid.NewGuid()),
            () => Exhibitions(client).GetAllExhibitionsAsync(),
            () => Exhibitions(client).GetCurrentExhibitionsAsync(),
            () => Exhibitions(client).GetExhibitionByIdAsync(Guid.NewGuid()),
            () => new UsersService(client).GetAllUsersAsync(),
            () => new UsersService(client).GetUserByIdAsync("id"),
            () => new UsersService(client).GetCurrentUserAsync(),
            () => new TagService(client).GetTagsAsync(),
            () => new TrashService(client).GetTrashAsync(TrashType.Tag, 1, 20),
            () => new CatalogService(client).GetGenresAsync(),
            () => new CatalogService(client).GetMuseumsAsync(),
            () => new CatalogService(client).GetTagsAsync(),
            () => new CatalogService(client).GetArtistsAsync(),
            () => new CatalogService(client).GetPaintingsAsync()
        ];

        foreach (var read in reads)
        {
            await read.Should().ThrowAsync<ApiException>();
        }
    }

    private static PaintingService Paintings(Client client) => new(client, NullLogger<PaintingService>.Instance);
    private static ArtistService Artists(Client client) => new(client, NullLogger<ArtistService>.Instance);
    private static ExhibitionsService Exhibitions(Client client) => new(client, NullLogger<ExhibitionsService>.Instance);
}
