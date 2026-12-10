using ArtGallery.Application.Contracts.Persistence;
using ArtGallery.Domain.Entities;
using ArtGallery.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace ArtGallery.Persistence.Repositories;

public class TagRepository : GenericRepository<Tag>, ITagRepository
{
    public TagRepository(ArtGalleryDbContext context) : base(context)
    {
    }

    /// <summary>
    /// Finds a tag by name. The comparison runs in SQL Server and uses the column's case-insensitive
    /// collation; string.Equals with a StringComparison cannot be translated to SQL.
    /// </summary>
    public async Task<Tag?> GetTagByNameAsync(string name, CancellationToken cancellationToken)
    {
        var normalizedName = name.Trim();
        return await _context.Set<Tag>()
            .AsNoTracking()
            .FirstOrDefaultAsync(t => t.Name == normalizedName, cancellationToken);
    }

    public async Task<IReadOnlyList<Tag>> GetAllTagsAsync(CancellationToken cancellationToken)
    {
        return await _context.Set<Tag>()
            .AsNoTracking()
            .OrderBy(t => t.Name)
            .ToListAsync(cancellationToken);
    }
}
