namespace ArtGallery.ClientApp.Layout;

public static class SiteSections
{
    /// <summary>Finds the section of a base-relative path such as <c>artists/{id}?tab=works</c>.</summary>
    public static SiteSection FromPath(string relativePath)
    {
        var path = relativePath.Split('?', '#')[0];

        return path.Split('/')[0].ToLowerInvariant() switch
        {
            "gallery" or "paintings" or "favorite-paintings" or "timeline" => SiteSection.Paintings,
            "artists" or "favorite-artists" => SiteSection.Artists,
            "exhibitions" => SiteSection.Exhibitions,
            _ => SiteSection.None
        };
    }
}
