using ArtGallery.Domain.Entities;

namespace ArtGallery.Application.Contracts.Persistence;

public interface IPaintingRepository : IGenericRepository<Painting>
{
    /// <summary>Loads the painting with all its details for reading only (not tracked).</summary>
    Task<Painting?> GetPaintingWithDetailsAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>Loads the same graph as <see cref="GetPaintingWithDetailsAsync"/>, tracked for changes.</summary>
    Task<Painting?> GetPaintingWithDetailsForUpdateAsync(Guid id, CancellationToken cancellationToken);
}
