using ArtGallery.Application.Contracts.Infrastructure;
using CloudinaryDotNet;

namespace ArtGallery.Infrastructure.Image;

/// <summary>How Cloudinary stores an uploaded image.</summary>
public static class ImageTransformations
{
    public static Transformation For(ImageKind kind) => kind switch
    {
        // "limit" fits the image into the box without cropping, and never enlarges it.
        ImageKind.Painting => new Transformation().Width(2000).Height(2000).Crop("limit"),
        ImageKind.Portrait => new Transformation().Width(500).Height(500).Crop("fill").Gravity("face"),
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, message: null)
    };
}
