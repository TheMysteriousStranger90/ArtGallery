using ArtGallery.ClientApp.Services.Interfaces;
using Microsoft.AspNetCore.Components.Authorization;

namespace ArtGallery.ClientApp.Services;

/// <summary>
/// The signed-in user's favorites, shared by every heart button on the page: the ids are loaded once,
/// and a change in one place shows everywhere. Another user signing in or out starts from nothing.
/// </summary>
public sealed class FavoritesStateService : IDisposable
{
    private readonly IPaintingService _paintingService;
    private readonly IArtistService _artistService;
    private readonly AuthenticationStateProvider _authentication;

    private readonly Dictionary<FavoriteKind, HashSet<Guid>> _ids = [];
    private readonly Dictionary<FavoriteKind, Task> _loading = [];
    private int _userVersion;

    public FavoritesStateService(IPaintingService paintingService, IArtistService artistService,
        AuthenticationStateProvider authentication)
    {
        _paintingService = paintingService;
        _artistService = artistService;
        _authentication = authentication;
        _authentication.AuthenticationStateChanged += OnAuthenticationStateChanged;
    }

    public event Action? OnChange;

    public bool Contains(FavoriteKind kind, Guid id) => _ids.TryGetValue(kind, out var ids) && ids.Contains(id);

    /// <summary>Loads the favorites unless they are loaded or on their way.</summary>
    public Task EnsureLoadedAsync(FavoriteKind kind)
    {
        if (_ids.ContainsKey(kind))
        {
            return Task.CompletedTask;
        }

        if (!_loading.TryGetValue(kind, out var loading) || loading.IsCompleted)
        {
            _loading[kind] = loading = LoadAsync(kind);
        }

        return loading;
    }

    /// <summary>Adds or removes a favorite. Returns false, and changes nothing, when the API refuses.</summary>
    public async Task<bool> SetAsync(FavoriteKind kind, Guid id, bool favorite)
    {
        var saved = await ((kind, favorite) switch
        {
            (FavoriteKind.Painting, true) => _paintingService.AddPaintingToFavoritesAsync(id),
            (FavoriteKind.Painting, false) => _paintingService.RemovePaintingFromFavoritesAsync(id),
            (FavoriteKind.Artist, true) => _artistService.AddArtistToFavoritesAsync(id),
            _ => _artistService.RemoveArtistFromFavoritesAsync(id)
        });

        if (saved && _ids.TryGetValue(kind, out var ids))
        {
            _ = favorite ? ids.Add(id) : ids.Remove(id);
            OnChange?.Invoke();
        }

        return saved;
    }

    public void Dispose() => _authentication.AuthenticationStateChanged -= OnAuthenticationStateChanged;

    private async Task LoadAsync(FavoriteKind kind)
    {
        var userVersion = _userVersion;
        HashSet<Guid>? ids;
        if (kind == FavoriteKind.Painting)
        {
            var paintings = await _paintingService.GetFavoritePaintingsAsync();
            ids = paintings.Success ? paintings.FavoritePaintings.Select(p => p.Id).ToHashSet() : null;
        }
        else
        {
            var artists = await _artistService.GetFavoriteArtistsAsync();
            ids = artists.Success ? artists.FavoriteArtists.Select(a => a.Id).ToHashSet() : null;
        }

        // After a failure nothing is stored, so the next page tries again (the service logged the reason).
        // An answer that arrives after the user changed belongs to the previous user.
        if (ids is not null && userVersion == _userVersion)
        {
            _ids[kind] = ids;
            OnChange?.Invoke();
        }
    }

    private void OnAuthenticationStateChanged(Task<AuthenticationState> state)
    {
        _userVersion++;
        _ids.Clear();
        _loading.Clear();
        OnChange?.Invoke();
    }
}
