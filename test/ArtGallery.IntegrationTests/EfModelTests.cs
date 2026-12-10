using ArtGallery.Identity.Context;
using ArtGallery.IntegrationTests.Infrastructure;
using ArtGallery.Persistence.Context;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace ArtGallery.IntegrationTests;

/// <summary>
/// The EF model must match the last migration snapshot. Non-deterministic HasData values
/// (for example DateTime.UtcNow) break this, and EF Core 9+ then refuses to run MigrateAsync at startup.
/// </summary>
[Collection(ApiCollectionDefinition.Name)]
public sealed class EfModelTests(ArtGalleryApiFactory factory)
{
    [Fact]
    public async Task ArtGalleryDbContext_ComparedToLastMigration_HasNoPendingModelChanges()
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<ArtGalleryDbContext>();

        var hasPendingChanges = context.Database.HasPendingModelChanges();

        hasPendingChanges.Should().BeFalse();
    }

    [Fact]
    public async Task ArtGalleryIdentityDbContext_ComparedToLastMigration_HasNoPendingModelChanges()
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<ArtGalleryIdentityDbContext>();

        var hasPendingChanges = context.Database.HasPendingModelChanges();

        hasPendingChanges.Should().BeFalse();
    }
}
