namespace ArtGallery.Application.DTOs;

/// <summary>The little that the timeline shows of a painting; it lists all of them at once.</summary>
public sealed record TimelinePaintingDto
{
    public Guid Id { get; init; }
    public string? Title { get; init; }
    public string? ArtistName { get; init; }
    public int CreationYear { get; init; }
    public string? ImageUrl { get; init; }
}
