namespace ArtGallery.ClientApp.Services.Interfaces;

/// <summary>Complete lists to choose from in forms and filters. Failures of the API are thrown.</summary>
public interface ICatalogService
{
    Task<IReadOnlyList<GenreDto>> GetGenresAsync();
    Task<IReadOnlyList<MuseumBriefDto>> GetMuseumsAsync();
    Task<IReadOnlyList<TagDto>> GetTagsAsync();

    /// <summary>Every artist, by last name. The API sends pages, so this may take several requests.</summary>
    Task<IReadOnlyList<ArtistDto>> GetArtistsAsync();

    /// <summary>Every painting, by title. The API sends pages, so this may take several requests.</summary>
    Task<IReadOnlyList<PaintingDto>> GetPaintingsAsync();
}
