namespace ArtGallery.Application.Contracts.Infrastructure;

/// <summary>What an uploaded image shows; it decides how the image is stored.</summary>
public enum ImageKind
{
    /// <summary>A work of art: stored whole, in its own proportions.</summary>
    Painting,

    /// <summary>A photo or portrait of an artist: a square around the face.</summary>
    Portrait
}
