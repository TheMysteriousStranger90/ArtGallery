using ArtGallery.ClientApp.Constants;

namespace ArtGallery.ClientApp.Services.Interfaces;

public interface IPaintingService
{
    Task<Pagination_1OfOfPaintingDtoAndApplicationAnd_0AndCulture_neutralAndPublicKeyToken_null> GetPaintingsAsync(
        int pageIndex = 1,
        int pageSize = 9,
        string search = "",
        Guid? artistId = null,
        Guid? genreId = null,
        Guid? museumId = null,
        Guid? tagId = null,
        PaintType? paintType = null,
        int? fromYear = null,
        int? toYear = null,
        string sort = "title",
        string apiVersion = "1.0");

    Task<PaintingDetailDto?> GetPaintingAsync(Guid id, string apiVersion = Const.DefaultApiVersion);

    /// <summary>Up to six paintings: by the same artist first, then of the same genre.</summary>
    Task<IReadOnlyCollection<PaintingDto>> GetSimilarPaintingsAsync(Guid id);

    /// <summary>Every painting from the oldest to the newest, in short form.</summary>
    Task<IReadOnlyCollection<TimelinePaintingDto>> GetTimelineAsync();

    Task<PaintingDto> CreatePaintingAsync(
        string title,
        string description,
        int creationYear,
        string medium,
        string? dimensions,
        FileParameter? image,
        PaintType paintType,
        Guid artistId,
        Guid? genreId,
        Guid? museumId,
        IEnumerable<Guid> tagIds,
        string apiVersion = "1.0");

    Task<PaintingDto> UpdatePaintingAsync(
        Guid paintingId,
        Guid id,
        string title,
        string description,
        int creationYear,
        string medium,
        string? dimensions,
        FileParameter? image,
        bool keepExistingImage,
        PaintType paintType,
        Guid artistId,
        Guid? genreId,
        Guid? museumId,
        IEnumerable<Guid> tagIds,
        string apiVersion = "1.0");

    Task<bool> DeletePaintingAsync(Guid id, string apiVersion = Const.DefaultApiVersion);
    Task<bool> AddPaintingToFavoritesAsync(Guid paintingId, string apiVersion = Const.DefaultApiVersion);
    Task<UserFavoritePaintingsResponse> GetFavoritePaintingsAsync(string apiVersion = Const.DefaultApiVersion);
    Task<bool> RemovePaintingFromFavoritesAsync(Guid paintingId, string apiVersion = Const.DefaultApiVersion);
}

