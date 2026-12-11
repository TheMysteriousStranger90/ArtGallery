using ArtGallery.Application.Contracts.Infrastructure;
using ArtGallery.Application.Models.Authentication;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using Microsoft.IdentityModel.Validators;

namespace ArtGallery.Infrastructure.ExternalAuth;

/// <summary>
/// Validates ID tokens from the Microsoft identity platform for a multitenant app that also accepts
/// personal accounts (the <c>common</c> authority). An ID token, unlike a Microsoft Graph access token,
/// is always a signed JWT whose audience is this application, so a token issued to another app is
/// refused.
/// </summary>
public sealed class MicrosoftIdTokenValidator(
    [FromKeyedServices(MicrosoftIdTokenValidator.SigningKeysServiceKey)]
    BaseConfigurationManager configurationManager,
    IOptions<MicrosoftAuthSettings> settings,
    TimeProvider timeProvider,
    ILogger<MicrosoftIdTokenValidator> logger) : IMicrosoftIdTokenValidator
{
    public const string MetadataAddress =
        "https://login.microsoftonline.com/common/v2.0/.well-known/openid-configuration";

    public const string HttpClientName = "microsoft-identity";

    /// <summary>Service key of the cached Microsoft OpenID configuration (signing keys).</summary>
    public const string SigningKeysServiceKey = "microsoft-identity";

    private static readonly TimeSpan ClockSkew = TimeSpan.FromMinutes(5);
    private static readonly JsonWebTokenHandler TokenHandler = new();

    public async Task<ExternalUserInfo?> ValidateAsync(string idToken, CancellationToken cancellationToken)
    {
        var clientId = settings.Value.ClientId;
        if (string.IsNullOrWhiteSpace(clientId))
        {
            logger.LogWarning("{Setting} is not configured: Microsoft sign-in is refused",
                $"{MicrosoftAuthSettings.SectionName}:ClientId");
            return null;
        }

        // Loads (or takes from the cache) the signing keys; the handler below reuses this configuration.
        await configurationManager.GetBaseConfigurationAsync(cancellationToken);

        var parameters = new TokenValidationParameters
        {
            ConfigurationManager = configurationManager,
            ValidAudience = clientId,
            IssuerValidator = ValidateIssuer,
            LifetimeValidator = ValidateLifetime,
            RequireSignedTokens = true,
            RequireExpirationTime = true
        };
        // The key must belong to the issuer of the token (keys of the common endpoint carry an issuer).
        parameters.EnableAadSigningKeyIssuerValidation();

        var result = await TokenHandler.ValidateTokenAsync(idToken, parameters);
        if (!result.IsValid)
        {
            logger.LogWarning("Microsoft ID token rejected: {Reason}", result.Exception?.GetType().Name);
            return null;
        }

        var token = (JsonWebToken)result.SecurityToken;
        var objectId = Claim(token, "oid");
        var email = Claim(token, "email") ?? Claim(token, "preferred_username");

        if (objectId is null || email is null || !email.Contains('@', StringComparison.Ordinal))
        {
            logger.LogWarning("Microsoft ID token has no user id or email");
            return null;
        }

        var (firstName, lastName) = Names(token);
        // oid is the id Microsoft Graph returns for the user, so logins linked earlier still match.
        return new ExternalUserInfo(objectId, email, firstName, lastName);
    }

    /// <summary>
    /// Multitenant rule: <c>tid</c> must be a GUID and <c>iss</c> exactly
    /// <c>https://login.microsoftonline.com/{tid}/v2.0</c>, which ties the token to its tenant.
    /// </summary>
    private static string ValidateIssuer(string issuer, SecurityToken securityToken,
        TokenValidationParameters validationParameters)
    {
        var tenantId = securityToken is JsonWebToken token ? Claim(token, "tid") : null;

        if (Guid.TryParse(tenantId, out _)
            && string.Equals(issuer, $"https://login.microsoftonline.com/{tenantId}/v2.0",
                StringComparison.Ordinal))
        {
            return issuer;
        }

        throw new SecurityTokenInvalidIssuerException("The issuer does not match the tenant of the token.");
    }

    private bool ValidateLifetime(DateTime? notBefore, DateTime? expires, SecurityToken securityToken,
        TokenValidationParameters validationParameters)
    {
        var now = timeProvider.GetUtcNow().UtcDateTime;
        return expires is not null
               && now < expires.Value + ClockSkew
               && (notBefore is null || now >= notBefore.Value - ClockSkew);
    }

    private static (string FirstName, string LastName) Names(JsonWebToken token)
    {
        var givenName = Claim(token, "given_name");
        var familyName = Claim(token, "family_name");
        if (givenName is not null || familyName is not null)
        {
            return (givenName ?? string.Empty, familyName ?? string.Empty);
        }

        // The profile scope always brings "name"; given_name/family_name are optional claims.
        var parts = (Claim(token, "name") ?? string.Empty).Split(' ', 2,
            StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        return (parts.ElementAtOrDefault(0) ?? string.Empty, parts.ElementAtOrDefault(1) ?? string.Empty);
    }

    private static string? Claim(JsonWebToken token, string type)
    {
        return token.TryGetPayloadValue<string>(type, out var value) && !string.IsNullOrWhiteSpace(value)
            ? value
            : null;
    }
}
