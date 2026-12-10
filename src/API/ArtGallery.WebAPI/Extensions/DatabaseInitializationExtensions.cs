using ArtGallery.Identity.Context;
using ArtGallery.Identity.SeedData;
using ArtGallery.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace ArtGallery.WebAPI.Extensions;

public static class DatabaseInitializationExtensions
{
    /// <summary>
    /// Applies pending migrations to both databases and seeds the roles. The demo users are seeded in
    /// Development, or anywhere with <c>Seed:DemoUsers=true</c>.
    /// </summary>
    public static async Task InitializeDatabasesAsync(this WebApplication app)
    {
        await using var scope = app.Services.CreateAsyncScope();
        var services = scope.ServiceProvider;
        var logger = services.GetRequiredService<ILoggerFactory>().CreateLogger(nameof(DatabaseInitializationExtensions));

        logger.LogInformation("Applying database migrations");
        await services.GetRequiredService<ArtGalleryDbContext>().Database.MigrateAsync();
        await services.GetRequiredService<ArtGalleryIdentityDbContext>().Database.MigrateAsync();

        logger.LogInformation("Seeding roles and users");
        var seedDemoUsers = app.Environment.IsDevelopment()
                            || app.Configuration.GetValue<bool>(SeedDataUserInitializer.DemoUsersConfigurationKey);
        await SeedDataUserInitializer.InitializeAsync(services, seedDemoUsers);

        logger.LogInformation("Database initialization completed");
    }
}
