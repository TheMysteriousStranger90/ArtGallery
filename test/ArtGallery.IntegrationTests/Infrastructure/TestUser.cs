namespace ArtGallery.IntegrationTests.Infrastructure;

/// <summary>
/// Demo accounts created by <c>SeedDataUserInitializer</c> (ArtGallery.Identity/SeedData).
/// </summary>
public sealed record TestUser(string Email, string Password)
{
    public static readonly TestUser Administrator = new("admin@artgallery.com", "Admin@123!");

    public static readonly TestUser RegularUser = new("maria@example.com", "User@123!");
}
