using ArtGallery.ClientApp.Constants;
using ArtGallery.ClientApp.Services.Interfaces;

namespace ArtGallery.ClientApp.Services;

public sealed class CatalogService(IClient client) : ICatalogService
{
    // The most the API sends at once.
    private const int PageSize = 50;

    public async Task<IReadOnlyList<GenreDto>> GetGenresAsync() =>
        (await client.GenresAsync(Const.DefaultApiVersion)).OrderBy(genre => genre.Name).ToList();

    public async Task<IReadOnlyList<MuseumBriefDto>> GetMuseumsAsync() =>
        (await client.MuseumsAllAsync(Const.DefaultApiVersion)).OrderBy(museum => museum.Name).ToList();

    public async Task<IReadOnlyList<TagDto>> GetTagsAsync() =>
        (await client.TagsAllAsync(Const.DefaultApiVersion)).OrderBy(tag => tag.Name).ToList();

    public Task<IReadOnlyList<ArtistDto>> GetArtistsAsync() => LoadEveryPageAsync(async pageIndex =>
    {
        var page = await client.ArtistsGET2Async(pageIndex, PageSize, "", "", "lastName", Const.DefaultApiVersion);
        return (page.Data, page.Count);
    }, artist => artist.Id);

    public Task<IReadOnlyList<PaintingDto>> GetPaintingsAsync() => LoadEveryPageAsync(async pageIndex =>
    {
        var page = await client.PaintingsGET2Async(pageIndex, PageSize, "", artistId: null, genreId: null,
            museumId: null, tagId: null, paintType: null, fromYear: null, toYear: null, "title", Const.DefaultApiVersion);
        return (page.Data, page.Count);
    }, painting => painting.Id);

    private static async Task<IReadOnlyList<T>> LoadEveryPageAsync<T>(
        Func<int, Task<(ICollection<T> Items, int Total)>> loadPage, Func<T, Guid> id)
    {
        var all = new List<T>();
        for (var pageIndex = 1; ; pageIndex++)
        {
            var (items, total) = await loadPage(pageIndex);
            all.AddRange(items);

            // An empty page also ends it: something may have been deleted since the first page.
            if (items.Count == 0 || all.Count >= total)
            {
                // Something added in the meantime moves the last item of a page to the next one.
                return all.DistinctBy(id).ToList();
            }
        }
    }
}
