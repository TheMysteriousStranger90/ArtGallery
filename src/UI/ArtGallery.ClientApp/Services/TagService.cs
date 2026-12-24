using ArtGallery.ClientApp.Constants;
using ArtGallery.ClientApp.Services.Interfaces;

namespace ArtGallery.ClientApp.Services;

public sealed class TagService(IClient client) : ITagService
{
    public Task<ICollection<TagDto>> GetTagsAsync() => client.TagsAllAsync(Const.DefaultApiVersion);

    public Task<TagDto> CreateTagAsync(string name) =>
        client.TagsPOSTAsync(Const.DefaultApiVersion, new CreateTagCommand { Name = name });

    public Task<TagDto> UpdateTagAsync(Guid id, string name) =>
        client.TagsPUTAsync(id, Const.DefaultApiVersion, new UpdateTagCommand { Id = id, Name = name });

    public Task DeleteTagAsync(Guid id) => client.TagsDELETEAsync(id, Const.DefaultApiVersion);
}
