namespace ArtGallery.ClientApp.Services.Interfaces;

/// <summary>Tags. API failures, such as a name that is already taken, reach the caller.</summary>
public interface ITagService
{
    Task<ICollection<TagDto>> GetTagsAsync();
    Task<TagDto> CreateTagAsync(string name);
    Task<TagDto> UpdateTagAsync(Guid id, string name);
    Task DeleteTagAsync(Guid id);
}
