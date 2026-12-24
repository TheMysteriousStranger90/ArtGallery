using ArtGallery.Application.Contracts.Persistence;
using ArtGallery.Application.DTOs;
using ArtGallery.Domain.Entities;
using ArtGallery.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace ArtGallery.Persistence.Repositories;

public class PaintingRepository : GenericRepository<Painting>, IPaintingRepository
{
    public PaintingRepository(ArtGalleryDbContext context) : base(context)
    {
    }

    public async Task<Painting?> GetPaintingWithDetailsAsync(Guid id, CancellationToken cancellationToken)
    {
        return await PaintingsWithDetails().AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
    }

    public async Task<Painting?> GetPaintingWithDetailsForUpdateAsync(Guid id, CancellationToken cancellationToken)
    {
        return await PaintingsWithDetails().FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
    }

    public async Task<IReadOnlyList<Painting>?> GetSimilarPaintingsAsync(Guid id, int count,
        CancellationToken cancellationToken)
    {
        var painting = await _context.Paintings
            .Where(p => p.Id == id)
            .Select(p => new { p.ArtistId, p.GenreId, p.CreationYear })
            .FirstOrDefaultAsync(cancellationToken);
        if (painting is null)
        {
            return null;
        }

        return await _context.Paintings
            .AsNoTracking()
            .Include(p => p.Artist)
            .Include(p => p.Genre)
            .Include(p => p.Museum)
            .ThenInclude(m => m.City)
            .ThenInclude(c => c.Country)
            .Where(p => p.Id != id && (p.ArtistId == painting.ArtistId
                                       || (painting.GenreId != null && p.GenreId == painting.GenreId)))
            .OrderByDescending(p => p.ArtistId == painting.ArtistId)
            .ThenBy(p => Math.Abs(p.CreationYear - painting.CreationYear))
            .ThenBy(p => p.Id)
            .Take(count)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<TimelinePaintingDto>> GetTimelineAsync(CancellationToken cancellationToken)
    {
        return await _context.Paintings
            .OrderBy(p => p.CreationYear)
            .ThenBy(p => p.Title)
            .ThenBy(p => p.Id)
            .Select(p => new TimelinePaintingDto
            {
                Id = p.Id,
                Title = p.Title,
                ArtistName = p.Artist.FirstName + " " + p.Artist.LastName,
                CreationYear = p.CreationYear,
                ImageUrl = p.ImageUrl
            })
            .ToListAsync(cancellationToken);
    }

    // Three collections (images, tags, exhibitions): split queries avoid multiplying their rows.
    private IQueryable<Painting> PaintingsWithDetails()
    {
        return _context.Paintings
            .Include(p => p.Artist)
            .Include(p => p.Genre)
            .Include(p => p.Museum)
            .ThenInclude(m => m.City)
            .ThenInclude(c => c.Country)
            .Include(p => p.PaintingImages)
            .Include(p => p.Tags)
            .ThenInclude(pt => pt.Tag)
            .Include(p => p.Exhibitions)
            .ThenInclude(pe => pe.Exhibition)
            .AsSplitQuery();
    }
}
