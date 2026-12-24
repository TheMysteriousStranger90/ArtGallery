namespace ArtGallery.ClientApp.ViewModels;

/// <summary>An image the user picked. The bytes are read once, so saving does not depend on the file input.</summary>
public sealed record SelectedImage(string FileName, string ContentType, byte[] Content);
