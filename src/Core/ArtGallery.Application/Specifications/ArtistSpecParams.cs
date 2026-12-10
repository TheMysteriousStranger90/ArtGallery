namespace ArtGallery.Application.Specifications;

public class ArtistSpecParams
{
    private const int MaxPageSize = 50;
    private const int DefaultPageSize = 10;

    private int _pageIndex = 1;

    /// <summary>1-based page number; values below 1 are treated as 1.</summary>
    public int PageIndex
    {
        get => _pageIndex;
        set => _pageIndex = value < 1 ? 1 : value;
    }

    private int _pageSize = DefaultPageSize;

    /// <summary>Items per page; values below 1 fall back to the default, values above the maximum are capped.</summary>
    public int PageSize
    {
        get => _pageSize;
        set => _pageSize = value < 1 ? DefaultPageSize : Math.Min(value, MaxPageSize);
    }

    /// <summary>Rows to skip for the current page, capped at <see cref="int.MaxValue"/> instead of overflowing.</summary>
    public int Skip => (int)Math.Min((long)PageSize * (PageIndex - 1), int.MaxValue);

    public string Sort { get; set; } = "lastName";
    public string? Nationality { get; set; }

    private string _search = "";

    public string Search
    {
        get => _search;
        set => _search = value?.ToLowerInvariant() ?? string.Empty;
    }
}
