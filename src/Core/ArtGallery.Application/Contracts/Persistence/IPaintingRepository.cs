using ArtGallery.Domain.Entities;

namespace ArtGallery.Application.Contracts.Persistence;

public interface IPaintingRepository : IGenericRepository<Painting>
{
    /// <summary>Loads the painting with all its details for reading only (not tracked).</summary>
    Task<Painting?> GetPaintingWithDetailsAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>Loads the same graph as <see cref="GetPaintingWithDetailsAsync"/>, tracked for changes.</summary>
    Task<Painting?> GetPaintingWithDetailsForUpdateAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>
    /// Lists other paintings by the same artist, then of the same genre, closest in time first.
    /// Returns <c>null</c> when the painting does not exist.
    /// </summary>
    Task<IReadOnlyList<Painting>?> GetSimilarPaintingsAsync(Guid id, int count, CancellationToken cancellationToken);
}
