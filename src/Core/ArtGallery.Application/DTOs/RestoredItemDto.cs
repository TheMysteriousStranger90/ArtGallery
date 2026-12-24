namespace ArtGallery.Application.DTOs;

/// <param name="Name">Name of the restored record.</param>
/// <param name="PaintingsCount">How many paintings came back together with a restored artist.</param>
public sealed record RestoredItemDto(string Name, int PaintingsCount);
