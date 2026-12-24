using ArtGallery.Domain.Entities;

namespace ArtGallery.Application.Contracts.Persistence;

public interface IArtistRepository : IGenericRepository<Artist>
{
    /// <summary>Loads the artist with biography, images and paintings for reading only (not tracked).</summary>
    Task<Artist?> GetArtistWithPaintingsAsync(Guid artistId, CancellationToken cancellationToken);

    /// <summary>Loads the same graph as <see cref="GetArtistWithPaintingsAsync"/>, tracked for changes.</summary>
    Task<Artist?> GetArtistWithPaintingsForUpdateAsync(Guid artistId, CancellationToken cancellationToken);

    /// <summary>
    /// Deletes the artist and all their paintings in one save, so that all of them get the same deletion time:
    /// restoring the artist finds these paintings by it.
    /// </summary>
    Task RemoveWithPaintingsAsync(Artist artist, CancellationToken cancellationToken);

    Task<IReadOnlyList<string>> GetAllNationalitiesAsync(CancellationToken cancellationToken);
}
