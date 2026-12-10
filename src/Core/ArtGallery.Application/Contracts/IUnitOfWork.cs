using ArtGallery.Application.Contracts.Persistence;
using ArtGallery.Domain.Common;

namespace ArtGallery.Application.Contracts;

/// <summary>
/// Scoped wrapper over the request's <c>ArtGalleryDbContext</c>. It does not own the context:
/// the DI container creates and disposes it.
/// </summary>
public interface IUnitOfWork
{
    IGenericRepository<TEntity> Repository<TEntity>() where TEntity : BaseEntity;
    IArtistRepository ArtistRepository { get; }
    IPaintingRepository PaintingRepository { get; }
    IExhibitionRepository ExhibitionRepository { get; }
    IMuseumRepository MuseumRepository { get; }
    IImageRepository ImageRepository { get; }
    IUserFavoritesRepository UserFavoritesRepository { get; }
    ITagRepository TagRepository { get; }
    Task<int> Complete();
    Task ExecuteWithTransactionAsync(Func<Task> operation);
    Task<T> ExecuteWithTransactionAsync<T>(Func<Task<T>> operation);
}
