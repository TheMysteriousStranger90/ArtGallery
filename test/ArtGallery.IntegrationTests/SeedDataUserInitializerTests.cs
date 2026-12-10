using ArtGallery.Identity.Context;
using ArtGallery.Identity.Extensions;
using ArtGallery.Identity.SeedData;
using ArtGallery.IntegrationTests.Infrastructure;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ArtGallery.IntegrationTests;

/// <summary>
/// Runs the seeder against its own, freshly migrated identity database on the shared container,
/// with the same service registration the API uses.
/// </summary>
[Collection(ApiCollectionDefinition.Name)]
public sealed class SeedDataUserInitializerTests(ArtGalleryApiFactory factory)
{
    private static readonly string[] ApplicationRoles = ["Administrator", "Moderator", "User"];

    [Fact]
    public async Task InitializeAsync_WithoutDemoUsers_CreatesRolesOnly()
    {
        await using var services = BuildIdentityServices("SeedWithoutDemoUsers");
        await using var scope = services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<ArtGalleryIdentityDbContext>();
        await context.Database.MigrateAsync();

        await SeedDataUserInitializer.InitializeAsync(scope.ServiceProvider, seedDemoUsers: false);

        (await context.Roles.Select(role => role.Name).ToListAsync()).Should().BeEquivalentTo(ApplicationRoles);
        (await context.Users.CountAsync()).Should().Be(0);
    }

    [Fact]
    public async Task InitializeAsync_WithDemoUsers_CreatesRolesAndDemoAccounts()
    {
        await using var services = BuildIdentityServices("SeedWithDemoUsers");
        await using var scope = services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<ArtGalleryIdentityDbContext>();
        await context.Database.MigrateAsync();

        await SeedDataUserInitializer.InitializeAsync(scope.ServiceProvider, seedDemoUsers: true);

        (await context.Roles.Select(role => role.Name).ToListAsync()).Should().BeEquivalentTo(ApplicationRoles);
        (await context.Users.Select(user => user.Email).ToListAsync())
            .Should().Contain([TestUser.Administrator.Email, TestUser.RegularUser.Email]);
    }

    private ServiceProvider BuildIdentityServices(string database)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:ArtGalleryIdentityDbConnection"] = factory.BuildConnectionString(database),
                ["JwtSettings:Key"] = ArtGalleryApiFactory.JwtSigningKey,
                ["JwtSettings:Issuer"] = ArtGalleryApiFactory.JwtIssuer,
                ["JwtSettings:Audience"] = ArtGalleryApiFactory.JwtAudience
            })
            .Build();

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddIdentityServices(configuration);

        return services.BuildServiceProvider();
    }
}
