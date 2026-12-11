using System.Collections.Concurrent;
using ArtGallery.Application.Contracts.Infrastructure;
using ArtGallery.Application.Models.Authentication;

namespace ArtGallery.IntegrationTests.Infrastructure;

/// <summary>
/// Stands in for Microsoft's ID token validation (a third-party boundary): tests register which ID token
/// identifies which Microsoft user. Unknown tokens count as invalid. The real validator has its own
/// unit tests (MicrosoftIdTokenValidatorTests).
/// </summary>
public sealed class FakeMicrosoftIdTokenValidator : IMicrosoftIdTokenValidator
{
    private readonly ConcurrentDictionary<string, ExternalUserInfo> _users = new();

    public void Register(string idToken, ExternalUserInfo user)
    {
        _users[idToken] = user;
    }

    public Task<ExternalUserInfo?> ValidateAsync(string idToken, CancellationToken cancellationToken)
    {
        return Task.FromResult(_users.TryGetValue(idToken, out var user) ? user : null);
    }
}
