using System.Collections.Concurrent;
using ArtGallery.Application.Contracts.Infrastructure;
using ArtGallery.Application.Models.Authentication;

namespace ArtGallery.IntegrationTests.Infrastructure;

/// <summary>
/// Stands in for Microsoft Graph (a third-party boundary): tests register which access token belongs
/// to which Microsoft profile. Unknown tokens are treated as rejected by Microsoft.
/// </summary>
public sealed class FakeMicrosoftGraphService : IMicrosoftGraphService
{
    private readonly ConcurrentDictionary<string, ExternalUserInfo> _profiles = new();

    public void Register(string accessToken, ExternalUserInfo profile)
    {
        _profiles[accessToken] = profile;
    }

    public Task<ExternalUserInfo?> GetCurrentUserAsync(string accessToken, CancellationToken cancellationToken)
    {
        return Task.FromResult(_profiles.TryGetValue(accessToken, out var profile) ? profile : null);
    }
}
