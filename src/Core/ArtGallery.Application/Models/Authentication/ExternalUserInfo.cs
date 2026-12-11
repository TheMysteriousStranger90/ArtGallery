namespace ArtGallery.Application.Models.Authentication;

/// <summary>
/// The signed-in user as reported by an external identity provider.
/// </summary>
/// <param name="ExternalId">The provider's stable user id (used as the login key).</param>
/// <param name="Email">The email the provider reports; it is not a proof of ownership.</param>
/// <param name="FirstName">Given name, empty when the provider has none.</param>
/// <param name="LastName">Surname, empty when the provider has none.</param>
public sealed record ExternalUserInfo(string ExternalId, string Email, string FirstName, string LastName);
