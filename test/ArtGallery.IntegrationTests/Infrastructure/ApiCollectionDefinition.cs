namespace ArtGallery.IntegrationTests.Infrastructure;

/// <summary>
/// Shares one <see cref="ArtGalleryApiFactory"/> (and one SQL Server container) across all API tests.
/// </summary>
[CollectionDefinition(Name)]
public sealed class ApiCollectionDefinition : ICollectionFixture<ArtGalleryApiFactory>
{
    public const string Name = "ArtGallery API";
}
