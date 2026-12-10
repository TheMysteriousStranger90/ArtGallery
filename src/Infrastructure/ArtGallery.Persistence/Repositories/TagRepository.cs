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
    public async Task<Tag?> GetTagByNameAsync(string name)
    {
        var normalizedName = name.Trim();

        return await _context.Set<Tag>()
            .FirstOrDefaultAsync(t => t.Name == normalizedName);
    }

    public async Task<IReadOnlyList<Tag>> GetAllTagsAsync()
    {
        return await _context.Set<Tag>()
            .OrderBy(t => t.Name)
            .ToListAsync();
    }
}
