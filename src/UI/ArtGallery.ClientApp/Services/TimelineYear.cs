namespace ArtGallery.ClientApp.Services;

public sealed record TimelineYear(int Year, IReadOnlyList<TimelinePaintingDto> Paintings);
