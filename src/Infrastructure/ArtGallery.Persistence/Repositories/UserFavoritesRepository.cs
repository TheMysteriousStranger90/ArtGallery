using ArtGallery.Application.Contracts.Persistence;
using ArtGallery.Domain.Entities;
using ArtGallery.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace ArtGallery.Persistence.Repositories;

public class UserFavoritesRepository : IUserFavoritesRepository
{
    private readonly ArtGalleryDbContext _context;

    public UserFavoritesRepository(ArtGalleryDbContext context)
    {
        _context = context;
    }

    public async Task<IReadOnlyList<UserFavoritePainting>> GetUserFavoritePaintingsAsync(string userId,
        CancellationToken cancellationToken)
    {
        return await _context.Set<UserFavoritePainting>()
            .AsNoTracking()
            .Include(ufp => ufp.Painting)
            .ThenInclude(p => p.Artist)
            .Where(ufp => ufp.UserId == userId)
            .ToListAsync(cancellationToken);
    }

    public async Task<bool> AddFavoritePaintingAsync(string userId, Guid paintingId,
        CancellationToken cancellationToken)
    {
        if (await IsPaintingFavoriteAsync(userId, paintingId, cancellationToken))
        {
            return false;
        }

        var favorite = new UserFavoritePainting { UserId = userId, PaintingId = paintingId };
        await _context.Set<UserFavoritePainting>().AddAsync(favorite, cancellationToken);
        return await _context.SaveChangesAsync(cancellationToken) > 0;
    }

    public async Task<bool> RemoveFavoritePaintingAsync(string userId, Guid paintingId,
        CancellationToken cancellationToken)
    {
        var favorite = await _context.Set<UserFavoritePainting>()
            .FirstOrDefaultAsync(ufp => ufp.UserId == userId && ufp.PaintingId == paintingId, cancellationToken);

        if (favorite == null)
        {
            return false;
        }

        _context.Set<UserFavoritePainting>().Remove(favorite);
        return await _context.SaveChangesAsync(cancellationToken) > 0;
    }

    public async Task<bool> IsPaintingFavoriteAsync(string userId, Guid paintingId,
        CancellationToken cancellationToken)
    {
        return await _context.Set<UserFavoritePainting>()
            .AnyAsync(ufp => ufp.UserId == userId && ufp.PaintingId == paintingId, cancellationToken);
    }

    public async Task<IReadOnlyList<UserFavoriteArtist>> GetUserFavoriteArtistsAsync(string userId,
        CancellationToken cancellationToken)
    {
        return await _context.Set<UserFavoriteArtist>()
            .AsNoTracking()
            .Include(ufa => ufa.Artist)
            .ThenInclude(a => a.ArtistImage.Where(ai => ai.IsMain))
            .Where(ufa => ufa.UserId == userId)
            .ToListAsync(cancellationToken);
    }

    public async Task<bool> AddFavoriteArtistAsync(string userId, Guid artistId,
        CancellationToken cancellationToken)
    {
        if (await IsArtistFavoriteAsync(userId, artistId, cancellationToken))
        {
            return false;
        }

        var favorite = new UserFavoriteArtist { UserId = userId, ArtistId = artistId };
        await _context.Set<UserFavoriteArtist>().AddAsync(favorite, cancellationToken);
        return await _context.SaveChangesAsync(cancellationToken) > 0;
    }

    public async Task<bool> RemoveFavoriteArtistAsync(string userId, Guid artistId,
        CancellationToken cancellationToken)
    {
        var favorite = await _context.Set<UserFavoriteArtist>()
            .FirstOrDefaultAsync(ufa => ufa.UserId == userId && ufa.ArtistId == artistId, cancellationToken);

        if (favorite == null)
        {
            return false;
        }

        _context.Set<UserFavoriteArtist>().Remove(favorite);
        return await _context.SaveChangesAsync(cancellationToken) > 0;
    }

    public async Task<bool> IsArtistFavoriteAsync(string userId, Guid artistId, CancellationToken cancellationToken)
    {
        return await _context.Set<UserFavoriteArtist>()
            .AnyAsync(ufa => ufa.UserId == userId && ufa.ArtistId == artistId, cancellationToken);
    }

    public async Task<IReadOnlyDictionary<string, FavoriteCounts>> CountFavoritesAsync(
        IReadOnlyCollection<string> userIds, CancellationToken cancellationToken)
    {
        var paintings = await _context.Set<UserFavoritePainting>()
            .Where(f => userIds.Contains(f.UserId))
            .GroupBy(f => f.UserId)
            .Select(g => new { UserId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.UserId, x => x.Count, cancellationToken);

        var artists = await _context.Set<UserFavoriteArtist>()
            .Where(f => userIds.Contains(f.UserId))
            .GroupBy(f => f.UserId)
            .Select(g => new { UserId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.UserId, x => x.Count, cancellationToken);

        return paintings.Keys.Union(artists.Keys).ToDictionary(
            userId => userId,
            userId => new FavoriteCounts(paintings.GetValueOrDefault(userId), artists.GetValueOrDefault(userId)));
    }
}
