using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using ArtGallery.Application.Contracts.Identity;
using ArtGallery.Application.Contracts.Infrastructure;
using ArtGallery.Application.Helpers;
using ArtGallery.Application.Models.Authentication;
using ArtGallery.Application.Responses;
using ArtGallery.Domain.Entities;
using MediatR;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace ArtGallery.Application.Features.Authentication.Commands;

/// <summary>
/// Signs a user in with a Microsoft access token.
/// An existing account is found only through its linked external login (provider + external id).
/// A new account is created only when the email is not registered yet; an external login is never
/// linked to an existing local account by email, because the provider's email is not a proof of
/// ownership of that account.
/// </summary>
public sealed class ExternalAuthCommandHandler(
    IUserManagerService userManagerService,
    IMicrosoftGraphService microsoftGraphService,
    IOptions<JwtSettings> jwtSettings,
    ILogger<ExternalAuthCommandHandler> logger)
    : IRequestHandler<ExternalAuthCommand, ExternalAuthResponse>
{
    public const string InvalidTokenCode = "external-auth.invalid-token";
    public const string EmailAlreadyRegisteredCode = "external-auth.email-already-registered";
    public const string ValidationFailedCode = "validation-failed";

    private const string DefaultRole = "User";

    public async Task<ExternalAuthResponse> Handle(ExternalAuthCommand request, CancellationToken cancellationToken)
    {
        var validation = await new ExternalAuthCommandValidator().ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            return Failure(ErrorKind.Validation, ValidationFailedCode, "The request is invalid.",
                validation.Errors.Select(error => error.ErrorMessage).ToList());
        }

        var provider = request.Provider!;
        logger.LogInformation("Processing external authentication for provider {Provider}", provider);

        var externalUser = await microsoftGraphService.GetCurrentUserAsync(request.AccessToken!, cancellationToken);
        if (externalUser is null)
        {
            return Failure(ErrorKind.Unauthorized, InvalidTokenCode, "The Microsoft access token is not valid.");
        }

        var userManager = userManagerService.UserManager;
        var isNewUser = false;
        var user = await userManager.FindByLoginAsync(provider, externalUser.ExternalId);

        if (user is null)
        {
            if (await userManager.FindByEmailAsync(externalUser.Email) is not null)
            {
                logger.LogWarning("External login for provider {Provider} refused: the email is already registered",
                    provider);
                return Failure(ErrorKind.Conflict, EmailAlreadyRegisteredCode,
                    "An account with this email already exists. Sign in with your password instead.");
            }

            user = await CreateUserWithLoginAsync(provider, externalUser);
            isNewUser = true;
        }

        var jwtToken = await GenerateTokenAsync(user);

        user.LastActive = DateTime.UtcNow;
        await userManager.UpdateAsync(user);

        logger.LogInformation("External authentication succeeded for user {UserId}", user.Id);

        return new ExternalAuthResponse
        {
            Id = user.Id,
            Token = jwtToken,
            Email = user.Email!,
            UserName = user.UserName!,
            Provider = provider,
            IsNewUser = isNewUser
        };
    }

    private async Task<ApplicationUser> CreateUserWithLoginAsync(string provider, ExternalUserInfo externalUser)
    {
        var userManager = userManagerService.UserManager;

        var user = new ApplicationUser
        {
            Email = externalUser.Email.ToLowerInvariant(),
            FirstName = externalUser.FirstName,
            LastName = externalUser.LastName,
            UserName = await GenerateUniqueUsernameAsync(externalUser),
            EmailConfirmed = true
        };

        var created = await userManager.CreateAsync(user);
        if (!created.Succeeded)
        {
            throw new InvalidOperationException(
                $"Creating a user for an external login failed: {Describe(created)}");
        }

        var loginAdded = await userManager.AddLoginAsync(user,
            new UserLoginInfo(provider, externalUser.ExternalId, provider));
        if (!loginAdded.Succeeded)
        {
            // Without the login the next sign-in would hit the email conflict; don't leave the user behind.
            await userManager.DeleteAsync(user);
            throw new InvalidOperationException(
                $"Linking the external login to the new user failed: {Describe(loginAdded)}");
        }

        await userManagerService.AddUserToRoleAsync(user, DefaultRole);
        logger.LogInformation("Created user {UserId} via external auth", user.Id);

        return user;
    }

    private async Task<string> GenerateUniqueUsernameAsync(ExternalUserInfo externalUser)
    {
        var baseUsername = $"{externalUser.FirstName}{externalUser.LastName}";
        if (string.IsNullOrWhiteSpace(baseUsername))
        {
            baseUsername = "user";
        }

        for (var attempt = 0; attempt < 10; attempt++)
        {
            var candidate = $"{baseUsername}{Random.Shared.Next(100, 999)}".ToLowerInvariant();
            if (!await userManagerService.UserExistsAsync(candidate))
            {
                return candidate;
            }
        }

        logger.LogError("Unable to generate a unique username after 10 attempts");
        throw new InvalidOperationException("Unable to generate a unique username.");
    }

    private async Task<string> GenerateTokenAsync(ApplicationUser user)
    {
        var settings = jwtSettings.Value;
        var userClaims = await userManagerService.UserManager.GetClaimsAsync(user);
        var roles = await userManagerService.GetUserRolesAsync(user);

        var roleClaims = new List<Claim>();
        foreach (var role in roles)
        {
            roleClaims.Add(new Claim(ClaimTypes.Role, role));
            roleClaims.Add(new Claim("roles", role));
        }

        var claims = new[]
            {
                new Claim(JwtRegisteredClaimNames.UniqueName, user.UserName!),
                new Claim(JwtRegisteredClaimNames.NameId, user.Id),
                new Claim(JwtRegisteredClaimNames.Email, user.Email!), new Claim("uid", user.Id),
                new Claim("first_name", user.FirstName), new Claim("last_name", user.LastName)
            }
            .Union(userClaims)
            .Union(roleClaims);

        var symmetricSecurityKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(settings.Key));
        var signingCredentials = new SigningCredentials(symmetricSecurityKey, SecurityAlgorithms.HmacSha256);

        var jwtSecurityToken = new JwtSecurityToken(
            issuer: settings.Issuer,
            audience: settings.Audience,
            claims: claims,
            expires: DateTime.UtcNow.AddMinutes(settings.DurationInMinutes),
            signingCredentials: signingCredentials);

        return new JwtSecurityTokenHandler().WriteToken(jwtSecurityToken);
    }

    private static ExternalAuthResponse Failure(ErrorKind kind, string code, string message,
        List<string>? validationErrors = null)
    {
        return new ExternalAuthResponse
        {
            Success = false,
            ErrorKind = kind,
            Code = code,
            Message = message,
            ValidationErrors = validationErrors
        };
    }

    private static string Describe(IdentityResult result)
    {
        return string.Join("; ", result.Errors.Select(error => error.Code));
    }
}
