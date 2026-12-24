using ArtGallery.ClientApp.ViewModels;

namespace ArtGallery.ClientApp.Services.Interfaces;

public interface IAuthenticationService
{
    /// <summary>Returns false for a wrong email or password; other API failures reach the caller.</summary>
    Task<bool> LoginAsync(LoginViewModel login);

    /// <summary>Creates the account and signs in. API failures reach the caller.</summary>
    Task RegisterAsync(RegisterViewModel registration);

    /// <summary>Signs in with an ID token from Microsoft. Returns false when the API does not accept it.</summary>
    Task<bool> MicrosoftAuthAsync(string idToken);

    Task LogoutAsync();
    Task<bool> IsAuthenticatedAsync();
}
