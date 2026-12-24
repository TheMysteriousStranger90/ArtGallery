using ArtGallery.Application.Contracts.Persistence;
using ArtGallery.Domain.Entities;
using ArtGallery.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace ArtGallery.Persistence.Repositories;

public class ArtistRepository : GenericRepository<Artist>, IArtistRepository
{
    public ArtistRepository(ArtGalleryDbContext context) : base(context)
    {
    }

    public async Task<Artist?> GetArtistWithPaintingsAsync(Guid artistId, CancellationToken cancellationToken)
    {
        return await ArtistsWithDetails().AsNoTracking()
            .FirstOrDefaultAsync(a => a.Id == artistId, cancellationToken);
    }

    public async Task<Artist?> GetArtistWithPaintingsForUpdateAsync(Guid artistId,
        CancellationToken cancellationToken)
    {
        return await ArtistsWithDetails().FirstOrDefaultAsync(a => a.Id == artistId, cancellationToken);
    }

    public async Task RemoveWithPaintingsAsync(Artist artist, CancellationToken cancellationToken)
    {
        var paintings = await _context.Paintings.Where(p => p.ArtistId == artist.Id).ToListAsync(cancellationToken);

        _context.Paintings.RemoveRange(paintings);
        _context.Artists.Remove(artist);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<string>> GetAllNationalitiesAsync(CancellationToken cancellationToken)
    {
        return await _context.Artists
            .Where(a => !string.IsNullOrEmpty(a.Nationality))
            .Select(a => a.Nationality)
            .Distinct()
            .ToListAsync(cancellationToken);
    }

    // Two collections (images, paintings): split queries avoid multiplying their rows.
    private IQueryable<Artist> ArtistsWithDetails()
    {
        return _context.Artists
            .Include(a => a.Biography)
            .Include(a => a.ArtistImage)
            .Include(a => a.Paintings)
            .ThenInclude(p => p.Genre)
            .AsSplitQuery();
    }
}
