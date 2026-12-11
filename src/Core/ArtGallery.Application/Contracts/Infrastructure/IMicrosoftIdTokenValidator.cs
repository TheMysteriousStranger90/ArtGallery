using ArtGallery.Application.Models.Authentication;

namespace ArtGallery.Application.Contracts.Infrastructure;

public interface IMicrosoftIdTokenValidator
{
    /// <summary>
    /// Validates a Microsoft identity platform ID token issued to this application (signature, audience
    /// = our client id, issuer of the user's tenant, lifetime) and returns the user it identifies.
    /// Returns <c>null</c> when the token is not valid or has no user id or email.
    /// </summary>
    Task<ExternalUserInfo?> ValidateAsync(string idToken, CancellationToken cancellationToken);
}
