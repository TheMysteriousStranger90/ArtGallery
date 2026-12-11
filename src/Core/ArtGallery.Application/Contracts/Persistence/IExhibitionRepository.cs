using ArtGallery.Domain.Entities;

namespace ArtGallery.Application.Contracts.Persistence;

/// <summary>All reads here are for display only: the entities are not tracked.</summary>
public interface IExhibitionRepository : IGenericRepository<Exhibition>
{
    Task<IReadOnlyList<Exhibition>> GetCurrentExhibitionsAsync(CancellationToken cancellationToken);
    Task<IReadOnlyList<Exhibition>> GetUpcomingExhibitionsAsync(CancellationToken cancellationToken);
    Task<IReadOnlyList<Exhibition>> GetPastExhibitionsAsync(CancellationToken cancellationToken);
    Task<Exhibition?> GetExhibitionWithPaintingsAsync(Guid exhibitionId, CancellationToken cancellationToken);
}
