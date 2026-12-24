using System.Net;
using System.Security.Claims;
using ArtGallery.ClientApp.Services;
using FluentAssertions;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.Extensions.Logging.Abstractions;

namespace ArtGallery.ClientApp.Tests;

public sealed class FavoritesStateServiceTests
{
    private static readonly Guid PaintingId = Guid.Parse("1c6aeae0-5c40-4085-8993-7d7b5db21135");

    private readonly TestAuthenticationStateProvider _authentication = new();

    [Fact]
    public async Task EnsureLoadedAsync_CalledByManyCards_SendsOneRequest()
    {
        using var handler = new StubHandler(HttpStatusCode.OK, FavoritesJson());
        using var http = new HttpClient(handler);
        using var favorites = CreateService(http);

        await Task.WhenAll(Enumerable.Range(0, 12).Select(_ => favorites.EnsureLoadedAsync(FavoriteKind.Painting)));

        handler.Requests.Should().Be(1);
        favorites.Contains(FavoriteKind.Painting, PaintingId).Should().BeTrue();
        favorites.Contains(FavoriteKind.Artist, PaintingId).Should().BeFalse();
    }

    [Fact]
    public async Task EnsureLoadedAsync_AfterAFailure_TriesAgain()
    {
        using var handler = new StubHandler(HttpStatusCode.InternalServerError);
        using var http = new HttpClient(handler);
        using var favorites = CreateService(http);

        await favorites.EnsureLoadedAsync(FavoriteKind.Painting);
        await favorites.EnsureLoadedAsync(FavoriteKind.Painting);

        handler.Requests.Should().Be(2);
    }

    [Fact]
    public async Task SetAsync_WhenTheApiFails_LeavesTheStateUnchanged()
    {
        using var handler = new StubHandler(HttpStatusCode.InternalServerError);
        using var http = new HttpClient(handler);
        using var favorites = CreateService(http);

        var saved = await favorites.SetAsync(FavoriteKind.Painting, PaintingId, favorite: true);

        saved.Should().BeFalse();
        favorites.Contains(FavoriteKind.Painting, PaintingId).Should().BeFalse();
    }

    [Fact]
    public async Task SignOut_ForgetsTheFavoritesOfThePreviousUser()
    {
        using var handler = new StubHandler(HttpStatusCode.OK, FavoritesJson());
        using var http = new HttpClient(handler);
        using var favorites = CreateService(http);
        await favorites.EnsureLoadedAsync(FavoriteKind.Painting);

        _authentication.SignOut();

        favorites.Contains(FavoriteKind.Painting, PaintingId).Should().BeFalse();
        await favorites.EnsureLoadedAsync(FavoriteKind.Painting);
        handler.Requests.Should().Be(2);
    }

    private static string FavoritesJson() =>
        $$"""{"success":true,"favoritePaintings":[{"id":"{{PaintingId}}"}],"favoriteArtists":[],"count":1}""";

    private FavoritesStateService CreateService(HttpClient http)
    {
        var client = new Client("https://api.test/", http);
        return new FavoritesStateService(new PaintingService(client, NullLogger<PaintingService>.Instance),
            new ArtistService(client, NullLogger<ArtistService>.Instance), _authentication);
    }

    private sealed class TestAuthenticationStateProvider : AuthenticationStateProvider
    {
        private static readonly Task<AuthenticationState> Anonymous =
            Task.FromResult(new AuthenticationState(new ClaimsPrincipal(new ClaimsIdentity())));

        public override Task<AuthenticationState> GetAuthenticationStateAsync() => Anonymous;

        public void SignOut() => NotifyAuthenticationStateChanged(Anonymous);
    }
}
