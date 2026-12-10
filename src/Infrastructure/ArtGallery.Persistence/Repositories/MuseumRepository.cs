using ArtGallery.Application.Contracts.Persistence;
using ArtGallery.Domain.Entities;
using ArtGallery.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace ArtGallery.Persistence.Repositories;

public class MuseumRepository : GenericRepository<Museum>, IMuseumRepository
{
    public MuseumRepository(ArtGalleryDbContext context) : base(context)
    {
    }

    public async Task<Museum?> GetMuseumWithPaintingsAsync(Guid museumId, CancellationToken cancellationToken)
    {
        return await _context.Museums
            .AsNoTracking()
            .Include(m => m.City)
            .ThenInclude(c => c.Country)
            .Include(m => m.Paintings)
            .ThenInclude(p => p.Artist)
            .FirstOrDefaultAsync(m => m.Id == museumId, cancellationToken);
    }
}
