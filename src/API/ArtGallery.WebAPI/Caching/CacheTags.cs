namespace ArtGallery.WebAPI.Caching;

/// <summary>HybridCache tags: one per cached area, removed as a whole after a write.</summary>
public static class CacheTags
{
    /// <summary>
    /// Paintings lists and details. They show the artist's name and the painting's exhibitions and tags,
    /// so writes to artists, exhibitions and tags remove this tag too.
    /// </summary>
    public const string Paintings = "paintings";
}
