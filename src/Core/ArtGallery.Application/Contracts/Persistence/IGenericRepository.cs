using System.Linq.Expressions;
using ArtGallery.Application.Specifications.Interfaces;
using ArtGallery.Domain.Common;

namespace ArtGallery.Application.Contracts.Persistence;

public interface IGenericRepository<T> where T : BaseEntity
{
    /// <summary>Loads a tracked entity, ready to be changed or removed.</summary>
    Task<T?> GetByIdAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>Lists entities for reading only: they are not tracked.</summary>
    Task<IReadOnlyList<T>> ListAsync(ISpecification<T> spec, CancellationToken cancellationToken);

    Task<int> CountAsync(ISpecification<T> spec, CancellationToken cancellationToken);
    Task AddAsync(T entity, CancellationToken cancellationToken);
    Task UpdateAsync(T entity, CancellationToken cancellationToken);
    Task RemoveAsync(T entity, CancellationToken cancellationToken);

    /// <summary>Removes the entities in one save (soft-deletable ones are only marked deleted).</summary>
    Task RemoveRangeAsync(IEnumerable<T> entities, CancellationToken cancellationToken);

    /// <summary>Loads the first matching entity, tracked.</summary>
    Task<T?> GetByConditionAsync(Expression<Func<T, bool>> predicate, CancellationToken cancellationToken);
}
