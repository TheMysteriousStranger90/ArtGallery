namespace ArtGallery.ClientApp.Services;

public static class LocalUrl
{
    /// <summary>
    /// The address to open after signing in: a page of this site, otherwise the home page. The value comes
    /// from the query string, so a link to the sign-in page could otherwise lead to another site.
    /// </summary>
    public static string OrHome(string? url)
    {
        var isLocal = url is ['/', ..] && !(url is ['/', '/' or '\\', ..]);
        var isAccountPage = isLocal && url!.Split('?', '#')[0].ToLowerInvariant() is "/login" or "/logout" or "/register";

        return isLocal && !isAccountPage ? url! : "/";
    }
}
