using ArtGallery.Domain.Entities;

namespace ArtGallery.Application.Contracts.Persistence;

public interface ITagRepository : IGenericRepository<Tag>
{
    /// <summary>Finds a tag by name (case-insensitive) for checks only: the tag is not tracked.</summary>
    Task<Tag?> GetTagByNameAsync(string name, CancellationToken cancellationToken);

    Task<IReadOnlyList<Tag>> GetAllTagsAsync(CancellationToken cancellationToken);
}
