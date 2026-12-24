namespace ArtGallery.Application.DTOs;

/// <summary>A deleted record. The fields after <see cref="DeletedAt"/> are filled only where they apply.</summary>
public sealed record TrashItemDto
{
    public Guid Id { get; init; }
    public string? Name { get; init; }
    public DateTimeOffset DeletedAt { get; init; }
    public string? ImageUrl { get; init; }

    /// <summary>Paintings only: the artist and whether the artist is deleted too, which blocks restoring.</summary>
    public string? ArtistName { get; init; }

    public bool IsArtistDeleted { get; init; }

    /// <summary>Artists only: how many paintings were deleted together with the artist and return with them.</summary>
    public int PaintingsCount { get; init; }

    /// <summary>Exhibitions only.</summary>
    public DateTime? StartDate { get; init; }

    public DateTime? EndDate { get; init; }
}
