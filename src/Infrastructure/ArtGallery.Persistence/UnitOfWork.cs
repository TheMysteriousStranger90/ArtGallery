using System.Collections;
using ArtGallery.Application.Contracts;
using ArtGallery.Application.Contracts.Persistence;
using ArtGallery.Domain.Common;
using ArtGallery.Persistence.Context;
using ArtGallery.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;

namespace ArtGallery.Persistence;

public class UnitOfWork : IUnitOfWork
{
    private readonly ArtGalleryDbContext _context;
    private readonly TimeProvider _timeProvider;
    private Hashtable? _repositories;

    private IArtistRepository? _artistRepository;
    private IPaintingRepository? _paintingRepository;
    private IExhibitionRepository? _exhibitionRepository;
    private IMuseumRepository? _museumRepository;
    private IImageRepository? _imageRepository;
    private IUserFavoritesRepository? _userFavoritesRepository;
    private ITagRepository? _tagRepository;
    private ITrashRepository? _trashRepository;

    public UnitOfWork(ArtGalleryDbContext context, TimeProvider timeProvider)
    {
        _context = context;
        _timeProvider = timeProvider;
    }

    public IArtistRepository ArtistRepository =>
        _artistRepository ??= new ArtistRepository(_context);

    public IPaintingRepository PaintingRepository =>
        _paintingRepository ??= new PaintingRepository(_context);

    public IExhibitionRepository ExhibitionRepository =>
        _exhibitionRepository ??= new ExhibitionRepository(_context, _timeProvider);

    public IMuseumRepository MuseumRepository =>
        _museumRepository ??= new MuseumRepository(_context);

    public IImageRepository ImageRepository =>
        _imageRepository ??= new ImageRepository(_context);

    public IUserFavoritesRepository UserFavoritesRepository =>
        _userFavoritesRepository ??= new UserFavoritesRepository(_context);

    public ITagRepository TagRepository =>
        _tagRepository ??= new TagRepository(_context);

    public ITrashRepository TrashRepository =>
        _trashRepository ??= new TrashRepository(_context);

    public IGenericRepository<TEntity> Repository<TEntity>() where TEntity : BaseEntity
    {
        if (_repositories == null)
        {
            _repositories = new Hashtable();
        }

        var type = typeof(TEntity).Name;

        if (!_repositories.ContainsKey(type))
        {
            var repositoryType = typeof(GenericRepository<>);
            var repositoryInstance = Activator.CreateInstance(
                repositoryType.MakeGenericType(typeof(TEntity)), _context);

            _repositories.Add(type, repositoryInstance);
        }

        return (IGenericRepository<TEntity>)_repositories[type]!;
    }

    public async Task<int> CompleteAsync(CancellationToken cancellationToken)
    {
        return await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task ExecuteWithTransactionAsync(Func<Task> operation, CancellationToken cancellationToken)
    {
        await ExecuteWithTransactionAsync(async () =>
        {
            await operation();
            return true;
        }, cancellationToken);
    }

    public async Task<T> ExecuteWithTransactionAsync<T>(Func<Task<T>> operation,
        CancellationToken cancellationToken)
    {
        var strategy = _context.Database.CreateExecutionStrategy();

        return await strategy.ExecuteAsync(async token =>
        {
            // Disposing a transaction that was not committed rolls it back, also after an exception.
            await using var transaction = await _context.Database.BeginTransactionAsync(token);
            var result = await operation();
            await transaction.CommitAsync(token);
            return result;
        }, cancellationToken);
    }
}
