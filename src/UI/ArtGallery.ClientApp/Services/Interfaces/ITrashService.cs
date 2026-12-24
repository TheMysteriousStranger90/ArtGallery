namespace ArtGallery.ClientApp.Services.Interfaces;

/// <summary>Deleted records, for administrators. Failures of the API are thrown.</summary>
public interface ITrashService
{
    Task<Pagination_1OfOfTrashItemDtoAndApplicationAnd_0AndCulture_neutralAndPublicKeyToken_null> GetTrashAsync(
        TrashType type, int pageIndex, int pageSize);

    /// <summary>An artist returns together with the paintings that were deleted with them.</summary>
    Task<RestoredItemDto> RestoreAsync(TrashType type, Guid id);
}
