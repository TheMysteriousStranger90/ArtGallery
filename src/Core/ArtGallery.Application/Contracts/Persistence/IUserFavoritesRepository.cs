using ArtGallery.Domain.Entities;

namespace ArtGallery.Application.Contracts.Persistence;

public interface IUserFavoritesRepository
{
    Task<IReadOnlyList<UserFavoritePainting>> GetUserFavoritePaintingsAsync(string userId,
        CancellationToken cancellationToken);

    Task<bool> AddFavoritePaintingAsync(string userId, Guid paintingId, CancellationToken cancellationToken);
    Task<bool> RemoveFavoritePaintingAsync(string userId, Guid paintingId, CancellationToken cancellationToken);
    Task<bool> IsPaintingFavoriteAsync(string userId, Guid paintingId, CancellationToken cancellationToken);

    Task<IReadOnlyList<UserFavoriteArtist>> GetUserFavoriteArtistsAsync(string userId,
        CancellationToken cancellationToken);

    Task<bool> AddFavoriteArtistAsync(string userId, Guid artistId, CancellationToken cancellationToken);
    Task<bool> RemoveFavoriteArtistAsync(string userId, Guid artistId, CancellationToken cancellationToken);
    Task<bool> IsArtistFavoriteAsync(string userId, Guid artistId, CancellationToken cancellationToken);

    /// <summary>
    /// Counts the favorites of several users in two queries. A user without favorites is missing
    /// from the result: use <see cref="FavoriteCounts.None"/> for them.
    /// </summary>
    Task<IReadOnlyDictionary<string, FavoriteCounts>> CountFavoritesAsync(IReadOnlyCollection<string> userIds,
        CancellationToken cancellationToken);
}
