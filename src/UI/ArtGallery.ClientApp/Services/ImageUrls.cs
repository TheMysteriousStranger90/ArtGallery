using System.Globalization;
using System.Text.RegularExpressions;

namespace ArtGallery.ClientApp.Services;

/// <summary>
/// Smaller versions of an image, for the hosts that can make them. The seeded originals are up to
/// several thousand pixels wide, far too heavy for a page with a dozen of them.
/// </summary>
public static partial class ImageUrls
{
    private const string CloudinaryUpload = "/image/upload/";

    /// <summary>
    /// The image at most <paramref name="width"/> pixels wide, or the URL itself for an unknown host.
    /// Wikimedia only serves fixed widths: use 250, 330, 500, 960, 1280, 1920 or 3840.
    /// </summary>
    public static string ForWidth(string url, int width)
    {
        if (WikimediaThumbnail().Match(url) is { Success: true } thumbnail)
        {
            return int.Parse(thumbnail.Groups["width"].Value, CultureInfo.InvariantCulture) > width
                ? $"{thumbnail.Groups["base"].Value}/{width}px-{thumbnail.Groups["name"].Value}"
                : url;
        }

        if (WikimediaOriginal().Match(url) is { Success: true } original)
        {
            var path = original.Groups["path"].Value;
            return $"{original.Groups["root"].Value}thumb/{path}/{width}px-{path[(path.LastIndexOf('/') + 1)..]}";
        }

        if (url.StartsWith("https://res.cloudinary.com/", StringComparison.Ordinal)
            && url.IndexOf(CloudinaryUpload, StringComparison.Ordinal) is var upload and > 0)
        {
            return url.Insert(upload + CloudinaryUpload.Length, $"c_limit,w_{width},q_auto,f_auto/");
        }

        return url;
    }

    /// <summary>The file a Wikimedia thumbnail was made from; any other URL stays as it is.</summary>
    public static string Original(string url) => WikimediaThumbnail().Match(url) is { Success: true } thumbnail
        ? thumbnail.Groups["base"].Value.Replace("/thumb/", "/", StringComparison.Ordinal)
        : url;

    /// <summary>A srcset value, or null when the host has no smaller versions.</summary>
    public static string? SourceSet(string url, IReadOnlyList<int> widths)
    {
        var sources = widths.Select(width => (Url: ForWidth(url, width), Width: width))
            .Where(source => source.Url != url)
            .ToList();

        return sources.Count == 0 ? null : string.Join(", ", sources.Select(source => $"{source.Url} {source.Width}w"));
    }

    [GeneratedRegex(@"^(?<base>https://upload\.wikimedia\.org/wikipedia/commons/thumb/\w/\w\w/[^/]+)/(?<width>\d{1,5})px-(?<name>[^/]+)$")]
    private static partial Regex WikimediaThumbnail();

    [GeneratedRegex(@"^(?<root>https://upload\.wikimedia\.org/wikipedia/commons/)(?<path>\w/\w\w/[^/]+\.(?:jpe?g|png))$",
        RegexOptions.IgnoreCase)]
    private static partial Regex WikimediaOriginal();
}
