namespace ArtGallery.Application.Contracts.Persistence;

/// <summary>How many paintings and artists a user has marked as favorite.</summary>
public sealed record FavoriteCounts(int Paintings, int Artists)
{
    public static FavoriteCounts None { get; } = new(0, 0);
}
