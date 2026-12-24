using System.Net;
using ArtGallery.ClientApp.Services;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;

namespace ArtGallery.ClientApp.Tests;

public sealed class ArtistServiceTests
{
    [Fact]
    public async Task UpdateArtistAsync_LivingArtistWithoutNewImage_OmitsImageAndDeathDate()
    {
        using var handler = new RecordingHandler(HttpStatusCode.OK);
        using var http = new HttpClient(handler);

        await CreateService(http).UpdateArtistAsync(Guid.NewGuid(), "Living", "Artist",
            new DateTimeOffset(1980, 5, 1, 0, 0, 0, TimeSpan.Zero), deathDate: null, "Testland", image: null,
            keepExistingImage: true, new BiographyDto { Content = "Content", ShortDescription = "Short" });

        handler.Fields.Should().NotContainKeys("Image", "DeathDate", "Biography.References");
        handler.Fields["Biography.Content"].Should().Equal("Content");
    }

    [Fact]
    public async Task UpdateArtistAsync_WithoutBiography_SendsNoBiographyFields()
    {
        using var handler = new RecordingHandler(HttpStatusCode.OK);
        using var http = new HttpClient(handler);

        await CreateService(http).UpdateArtistAsync(Guid.NewGuid(), "No", "Biography", birthDate: null,
            deathDate: null, nationality: null, image: null, keepExistingImage: true, biography: null);

        handler.Fields.Keys.Should().NotContain(name => name.StartsWith("Biography"));
        handler.Fields.Should().NotContainKeys("BirthDate", "Nationality");
    }

    [Fact]
    public async Task CreateArtistAsync_WithOnlyTheName_OmitsEverythingElse()
    {
        using var handler = new RecordingHandler(HttpStatusCode.Created);
        using var http = new HttpClient(handler);

        await CreateService(http).CreateArtistAsync("Only", "Name", birthDate: null, deathDate: null,
            nationality: null, image: null, biographyContent: null, biographyShortDescription: null,
            biographyReferences: null);

        handler.Fields.Keys.Should().BeEquivalentTo("FirstName", "LastName");
    }

    [Fact]
    public async Task UpdateArtistAsync_WithBlankNewBiography_SendsNoBiographyFields()
    {
        using var handler = new RecordingHandler(HttpStatusCode.OK);
        using var http = new HttpClient(handler);

        await CreateService(http).UpdateArtistAsync(Guid.NewGuid(), "Blank", "Biography", birthDate: null,
            deathDate: null, nationality: null, image: null, keepExistingImage: true,
            new BiographyDto { Id = Guid.Empty, Content = "", ShortDescription = " ", References = null });

        handler.Fields.Keys.Should().NotContain(name => name.StartsWith("Biography"));
    }

    [Fact]
    public async Task UpdateArtistAsync_ClearingAnExistingBiography_SendsItSoTheApiCanRejectIt()
    {
        using var handler = new RecordingHandler(HttpStatusCode.OK);
        using var http = new HttpClient(handler);
        var biographyId = Guid.NewGuid();

        await CreateService(http).UpdateArtistAsync(Guid.NewGuid(), "Cleared", "Biography", birthDate: null,
            deathDate: null, nationality: null, image: null, keepExistingImage: true,
            new BiographyDto { Id = biographyId, Content = "", ShortDescription = "" });

        handler.Fields["Biography.Id"].Should().Equal(biographyId.ToString());
    }

    [Fact]
    public async Task CreateArtistAsync_WithBlankBiography_SendsNoBiographyFields()
    {
        using var handler = new RecordingHandler(HttpStatusCode.Created);
        using var http = new HttpClient(handler);

        await CreateService(http).CreateArtistAsync("Blank", "Biography", birthDate: null, deathDate: null,
            nationality: null, image: null, biographyContent: "", biographyShortDescription: "",
            biographyReferences: "");

        handler.Fields.Keys.Should().NotContain(name => name.StartsWith("Biography"));
    }

    private static ArtistService CreateService(HttpClient http) =>
        new(new Client("https://api.test/", http), NullLogger<ArtistService>.Instance);
}
