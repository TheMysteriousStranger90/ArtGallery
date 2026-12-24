using System.Net;
using ArtGallery.ClientApp.Services;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;

namespace ArtGallery.ClientApp.Tests;

public sealed class PaintingServiceTests
{
    [Fact]
    public async Task UpdatePaintingAsync_WithoutNewImage_SendsTheFormWithoutImage()
    {
        using var handler = new RecordingHandler(HttpStatusCode.OK);
        using var http = new HttpClient(handler);
        var id = Guid.NewGuid();

        await CreateService(http).UpdatePaintingAsync(id, id, "Title", "Description", 1900, "Oil", "50 x 40 cm",
            image: null, keepExistingImage: true, PaintType._0, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), []);

        handler.Fields.Should().NotContainKey("Image");
        handler.Fields["Title"].Should().Equal("Title");
        handler.Fields["KeepExistingImage"].Should().ContainSingle().Which.Should().BeEquivalentTo("true");
    }

    [Fact]
    public async Task UpdatePaintingAsync_WithoutOptionalFields_OmitsThem()
    {
        using var handler = new RecordingHandler(HttpStatusCode.OK);
        using var http = new HttpClient(handler);
        var id = Guid.NewGuid();

        await CreateService(http).UpdatePaintingAsync(id, id, "Title", "Description", 1900, "Oil", dimensions: null,
            image: null, keepExistingImage: true, PaintType._0, Guid.NewGuid(), genreId: null, museumId: null, []);

        handler.Fields.Should().NotContainKeys("Dimensions", "GenreId", "MuseumId");
    }

    [Fact]
    public async Task UpdatePaintingAsync_WithNewImage_SendsTheFile()
    {
        using var handler = new RecordingHandler(HttpStatusCode.OK);
        using var http = new HttpClient(handler);
        using var file = new MemoryStream("image bytes"u8.ToArray());
        var id = Guid.NewGuid();

        await CreateService(http).UpdatePaintingAsync(id, id, "Title", "Description", 1900, "Oil", "50 x 40 cm",
            new FileParameter(file, "new.png", "image/png"), keepExistingImage: false, PaintType._0, Guid.NewGuid(),
            genreId: null, museumId: null, []);

        handler.Fields["Image"].Should().Equal("image bytes");
    }

    [Fact]
    public async Task CreatePaintingAsync_WithoutOptionalFields_OmitsThem()
    {
        using var handler = new RecordingHandler(HttpStatusCode.Created);
        using var http = new HttpClient(handler);

        await CreateService(http).CreatePaintingAsync("Title", "Description", 1900, "Oil", dimensions: null,
            image: null, PaintType._0, Guid.NewGuid(), genreId: null, museumId: null, []);

        handler.Fields.Should().NotContainKeys("Image", "Dimensions", "GenreId", "MuseumId");
    }

    [Fact]
    public async Task UpdatePaintingAsync_WithTags_SendsEveryTag()
    {
        using var handler = new RecordingHandler(HttpStatusCode.OK);
        using var http = new HttpClient(handler);
        var id = Guid.NewGuid();
        Guid[] tags = [Guid.NewGuid(), Guid.NewGuid()];

        await CreateService(http).UpdatePaintingAsync(id, id, "Title", "Description", 1900, "Oil", dimensions: null,
            image: null, keepExistingImage: true, PaintType._0, Guid.NewGuid(), genreId: null, museumId: null, tags);

        handler.Fields["TagIds"].Should().Equal(tags.Select(tag => tag.ToString()));
    }

    private static PaintingService CreateService(HttpClient http) =>
        new(new Client("https://api.test/", http), NullLogger<PaintingService>.Instance);
}
