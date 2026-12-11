using ArtGallery.Domain.Entities;

namespace ArtGallery.Application.Contracts.Persistence;

public interface IMuseumRepository : IGenericRepository<Museum>
{
    /// <summary>Loads the museum with its city and paintings for reading only (not tracked).</summary>
    Task<Museum?> GetMuseumWithPaintingsAsync(Guid museumId, CancellationToken cancellationToken);
}
