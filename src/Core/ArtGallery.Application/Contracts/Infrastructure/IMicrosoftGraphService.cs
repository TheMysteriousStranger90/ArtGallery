using ArtGallery.Application.Models.Authentication;

namespace ArtGallery.Application.Contracts.Infrastructure;

public interface IMicrosoftGraphService
{
    /// <summary>
    /// Resolves the owner of a Microsoft access token through Microsoft Graph <c>/me</c>.
    /// Returns <c>null</c> when Microsoft rejects the token or the profile has no id or email.
    /// </summary>
    Task<ExternalUserInfo?> GetCurrentUserAsync(string accessToken, CancellationToken cancellationToken);
}
