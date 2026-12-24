using ArtGallery.Application.DTOs;
using ArtGallery.Application.Models;
using ArtGallery.Domain.Common;
using ArtGallery.Domain.Entities;

namespace ArtGallery.Application.Contracts.Persistence;

/// <summary>The only place that reads deleted rows on purpose, past the query filters.</summary>
public interface ITrashRepository
{
    /// <summary>Lists deleted records for reading only, the last deleted first.</summary>
    Task<IReadOnlyList<TrashItemDto>> ListAsync(TrashType type, int skip, int take, CancellationToken cancellationToken);

    Task<int> CountAsync(TrashType type, CancellationToken cancellationToken);

    /// <summary>Loads a deleted entity, tracked for changes; <c>null</c> when it does not exist or is not deleted.</summary>
    Task<T?> GetDeletedAsync<T>(Guid id, CancellationToken cancellationToken) where T : BaseEntity, ISoftDeletable;

    /// <summary>Loads the paintings that were deleted together with the artist, tracked for changes.</summary>
    Task<IReadOnlyList<Painting>> GetPaintingsDeletedWithArtistAsync(Artist artist, CancellationToken cancellationToken);
}
