using ArtGallery.ClientApp.Auth;
using ArtGallery.ClientApp.Constants;
using ArtGallery.ClientApp.Services.Interfaces;
using ArtGallery.ClientApp.ViewModels;

namespace ArtGallery.ClientApp.Services;

public sealed class AuthenticationService(
    IClient client,
    ITokenService tokenService,
    CustomAuthenticationStateProvider authenticationState,
    ILogger<AuthenticationService> logger) : IAuthenticationService
{
    public async Task<bool> LoginAsync(LoginViewModel login)
    {
        try
        {
            var response = await client.AuthenticateAsync(Const.DefaultApiVersion,
                new AuthenticateCommand { Email = login.Email, Password = login.Password });

            await authenticationState.SetUserAuthenticatedAsync(response.Token);
            return true;
        }
        catch (ApiException ex) when (ex.StatusCode == 401)
        {
            return false;
        }
    }

    public async Task RegisterAsync(RegisterViewModel registration)
    {
        var response = await client.RegisterAsync(Const.DefaultApiVersion, new RegisterCommand
        {
            FirstName = registration.FirstName,
            LastName = registration.LastName,
            Email = registration.Email,
            Password = registration.Password,
            ConfirmPassword = registration.ConfirmPassword
        });

        await authenticationState.SetUserAuthenticatedAsync(response.Token);
    }

    public async Task<bool> MicrosoftAuthAsync(string idToken)
    {
        try
        {
            var response = await client.MicrosoftAuthAsync(Const.DefaultApiVersion,
                new ExternalAuthRequest { Provider = "Microsoft", IdToken = idToken, ReturnUrl = "/" });

            await authenticationState.SetUserAuthenticatedAsync(response.Token);
            return true;
        }
        catch (ApiException ex) when (ex.StatusCode is 400 or 401)
        {
            logger.LogWarning(ex, "The API did not accept the Microsoft sign-in");
            return false;
        }
    }

    public Task LogoutAsync() => authenticationState.SetUserLoggedOutAsync();

    public Task<bool> IsAuthenticatedAsync() => tokenService.IsTokenValidAsync();
}
