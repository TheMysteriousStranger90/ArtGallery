using System.Text.RegularExpressions;
using ArtGallery.Application.Contracts;
using ArtGallery.IntegrationTests.Infrastructure;
using ArtGallery.Persistence.Context;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.DependencyInjection;

namespace ArtGallery.IntegrationTests;

[Collection(ApiCollectionDefinition.Name)]
public sealed partial class SeedImageUrlsTests(ArtGalleryApiFactory factory)
{
    private const string PreviousMigration = "20261210095338_FixSeedDataTimestamps";
    private const string OwnImageUrl = "https://images.test/my-own-primavera.jpg";

    /// <summary>Wikimedia answers 400 for any other thumbnail width.</summary>
    private static readonly string[] AllowedThumbnailWidths = ["250", "330", "500", "960", "1280", "1920", "3840"];

    [Fact]
    public async Task SeededImageUrls_UseOnlyThumbnailWidthsWikimediaServes()
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<ArtGalleryDbContext>();

        var urls = await context.Paintings.Select(p => p.ImageUrl)
            .Concat(context.ArtistImages.Select(i => i.PictureUrl))
            .Where(url => url.StartsWith("https://upload.wikimedia.org/"))
            .ToListAsync();

        urls.Should().HaveCountGreaterThan(20);
        urls.Select(url => ThumbnailWidth().Match(url)).Where(match => match.Success)
            .Select(match => match.Groups[1].Value)
            .Should().NotBeEmpty().And.OnlyContain(width => AllowedThumbnailWidths.Contains(width));
    }

    [Fact]
    public async Task FixBrokenSeedImageUrls_KeepsAnImageThatWasReplacedInTheApplication()
    {
        await using var scope = factory.Services.CreateAsyncScope();
        await using var context = CreateContextForNewDatabase(scope.ServiceProvider);
        await context.GetService<IMigrator>().MigrateAsync(PreviousMigration);
        await context.Paintings.Where(p => p.Title == "Primavera")
            .ExecuteUpdateAsync(update => update.SetProperty(p => p.ImageUrl, OwnImageUrl));

        await context.Database.MigrateAsync();

        var urls = await context.Paintings.Where(p => p.Title == "Primavera" || p.Title == "Mona Lisa")
            .ToDictionaryAsync(p => p.Title, p => p.ImageUrl);
        await context.Database.EnsureDeletedAsync();
        urls["Primavera"].Should().Be(OwnImageUrl);
        urls["Mona Lisa"].Should().Contain("/1280px-");
    }

    private ArtGalleryDbContext CreateContextForNewDatabase(IServiceProvider services)
    {
        var options = new DbContextOptionsBuilder<ArtGalleryDbContext>()
            .UseSqlServer(factory.BuildConnectionString($"SeedUrls_{Guid.NewGuid():N}"))
            .Options;
        return new ArtGalleryDbContext(options, services.GetRequiredService<ILoggedInUserService>(), TimeProvider.System);
    }

    [GeneratedRegex(@"/(\d+)px-")]
    private static partial Regex ThumbnailWidth();
}
