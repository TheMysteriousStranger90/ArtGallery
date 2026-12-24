using ArtGallery.ClientApp.Services;

namespace ArtGallery.ClientApp.ViewModels;

/// <summary>What happens to a record's image when its form is saved: keep it (default), replace it or remove it.</summary>
public sealed class ImageSelection(string? currentUrl = null)
{
    private static readonly HashSet<string> AllowedContentTypes =
        new(["image/jpeg", "image/png", "image/webp", "image/gif"], StringComparer.OrdinalIgnoreCase);

    private bool _removed;

    public string? CurrentUrl { get; } = string.IsNullOrWhiteSpace(currentUrl) ? null : currentUrl;
    public SelectedImage? NewImage { get; private set; }

    public bool KeepExisting => NewImage is null && !_removed;
    public bool HasChanges => !KeepExisting;

    public string? PreviewUrl => NewImage is { } image
        ? $"data:{image.ContentType};base64,{Convert.ToBase64String(image.Content)}"
        : _removed ? null : CurrentUrl;

    public void Select(SelectedImage image) => NewImage = image;

    public void Remove()
    {
        NewImage = null;
        _removed = true;
    }

    public void Undo()
    {
        NewImage = null;
        _removed = false;
    }

    public FileParameter? ToFileParameter() => NewImage is { } image
        ? new FileParameter(new MemoryStream(image.Content), image.FileName, image.ContentType)
        : null;

    /// <summary>Returns why the file cannot be used, or null when it can.</summary>
    public static string? Validate(string contentType, long size, long maxBytes)
    {
        if (!AllowedContentTypes.Contains(contentType))
        {
            return "Choose a JPEG, PNG, WebP or GIF image.";
        }

        if (size == 0)
        {
            return "This file is empty. Choose another image.";
        }

        return size > maxBytes
            ? $"This image is larger than {maxBytes / (1024 * 1024)} MB. Choose a smaller file."
            : null;
    }
}
