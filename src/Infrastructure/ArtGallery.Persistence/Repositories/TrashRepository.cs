using ArtGallery.Application.Contracts.Persistence;
using ArtGallery.Application.DTOs;
using ArtGallery.Application.Models;
using ArtGallery.Domain.Common;
using ArtGallery.Domain.Entities;
using ArtGallery.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace ArtGallery.Persistence.Repositories;

public sealed class TrashRepository(ArtGalleryDbContext context) : ITrashRepository
{
    public async Task<IReadOnlyList<TrashItemDto>> ListAsync(TrashType type, int skip, int take,
        CancellationToken cancellationToken)
    {
        var rows = type switch
        {
            TrashType.Artist => Page<Artist>().Select(artist => new Row
            {
                Id = artist.Id,
                Name = artist.FirstName + " " + artist.LastName,
                DeletedAt = artist.LastModifiedDate ?? artist.CreatedDate,
                ImageUrl = artist.ArtistImage.Where(image => image.IsMain).Select(image => image.PictureUrl)
                    .FirstOrDefault(),
                PaintingsCount = artist.Paintings.Count(painting => painting.IsDeleted
                                                                    && painting.LastModifiedDate == artist.LastModifiedDate)
            }),
            TrashType.Painting => Page<Painting>().Select(painting => new Row
            {
                Id = painting.Id,
                Name = painting.Title,
                DeletedAt = painting.LastModifiedDate ?? painting.CreatedDate,
                ImageUrl = painting.ImageUrl,
                ArtistName = painting.Artist.FirstName + " " + painting.Artist.LastName,
                IsArtistDeleted = painting.Artist.IsDeleted
            }),
            TrashType.Exhibition => Page<Exhibition>().Select(exhibition => new Row
            {
                Id = exhibition.Id,
                Name = exhibition.Title,
                DeletedAt = exhibition.LastModifiedDate ?? exhibition.CreatedDate,
                StartDate = exhibition.StartDate,
                EndDate = exhibition.EndDate
            }),
            TrashType.Tag => Page<Tag>().Select(tag => new Row
            {
                Id = tag.Id,
                Name = tag.Name,
                DeletedAt = tag.LastModifiedDate ?? tag.CreatedDate
            }),
            _ => throw new ArgumentOutOfRangeException(nameof(type), type, message: null)
        };

        return (await rows.ToListAsync(cancellationToken)).ConvertAll(row => row.ToDto());

        IQueryable<T> Page<T>() where T : BaseEntity, ISoftDeletable => Deleted<T>()
            .AsNoTracking()
            .OrderByDescending(entity => entity.LastModifiedDate)
            .ThenBy(entity => entity.Id)
            .Skip(skip)
            .Take(take);
    }

    public Task<int> CountAsync(TrashType type, CancellationToken cancellationToken) => type switch
    {
        TrashType.Artist => Deleted<Artist>().CountAsync(cancellationToken),
        TrashType.Painting => Deleted<Painting>().CountAsync(cancellationToken),
        TrashType.Exhibition => Deleted<Exhibition>().CountAsync(cancellationToken),
        TrashType.Tag => Deleted<Tag>().CountAsync(cancellationToken),
        _ => throw new ArgumentOutOfRangeException(nameof(type), type, message: null)
    };

    public Task<T?> GetDeletedAsync<T>(Guid id, CancellationToken cancellationToken)
        where T : BaseEntity, ISoftDeletable =>
        Deleted<T>().FirstOrDefaultAsync(entity => entity.Id == id, cancellationToken);

    // Deleting an artist marks its paintings in the same save, so they carry the same time.
    public async Task<IReadOnlyList<Painting>> GetPaintingsDeletedWithArtistAsync(Artist artist,
        CancellationToken cancellationToken) =>
        await Deleted<Painting>()
            .Where(painting => painting.ArtistId == artist.Id && painting.LastModifiedDate == artist.LastModifiedDate)
            .ToListAsync(cancellationToken);

    private IQueryable<T> Deleted<T>() where T : BaseEntity, ISoftDeletable =>
        context.Set<T>().IgnoreQueryFilters().Where(entity => ((BaseEntity)entity).IsDeleted);

    // The database returns the UTC times without their kind; ToDto adds it.
    private sealed class Row
    {
        public Guid Id { get; init; }
        public string Name { get; init; } = string.Empty;
        public DateTime DeletedAt { get; init; }
        public string? ImageUrl { get; init; }
        public string? ArtistName { get; init; }
        public bool IsArtistDeleted { get; init; }
        public int PaintingsCount { get; init; }
        public DateTime? StartDate { get; init; }
        public DateTime? EndDate { get; init; }

        public TrashItemDto ToDto() => new()
        {
            Id = Id,
            Name = Name,
            DeletedAt = new DateTimeOffset(DateTime.SpecifyKind(DeletedAt, DateTimeKind.Utc)),
            ImageUrl = ImageUrl,
            ArtistName = ArtistName,
            IsArtistDeleted = IsArtistDeleted,
            PaintingsCount = PaintingsCount,
            StartDate = StartDate,
            EndDate = EndDate
        };
    }
}
