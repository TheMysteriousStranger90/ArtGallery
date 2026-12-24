using ArtGallery.ClientApp.Constants;
using ArtGallery.ClientApp.Services.Interfaces;

namespace ArtGallery.ClientApp.Services;

public sealed class TrashService(IClient client) : ITrashService
{
    public Task<Pagination_1OfOfTrashItemDtoAndApplicationAnd_0AndCulture_neutralAndPublicKeyToken_null> GetTrashAsync(
        TrashType type, int pageIndex, int pageSize) =>
        client.TrashAsync(type, pageIndex, pageSize, Const.DefaultApiVersion);

    public Task<RestoredItemDto> RestoreAsync(TrashType type, Guid id) =>
        client.RestoreAsync(type, id, Const.DefaultApiVersion);
}
