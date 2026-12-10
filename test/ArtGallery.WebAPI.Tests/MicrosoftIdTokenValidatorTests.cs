using System.Security.Cryptography;
using ArtGallery.Infrastructure.ExternalAuth;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Protocols;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;

namespace ArtGallery.WebAPI.Tests;

/// <summary>
/// Real validation code against a signing key made by the test and served as Microsoft's
/// tenant-independent configuration would serve it. No network.
/// </summary>
public sealed class MicrosoftIdTokenValidatorTests : IDisposable
{
    private const string ClientId = "11111111-2222-3333-4444-555555555555";
    private const string TenantId = "aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee";
    private const string IssuerTemplate = "https://login.microsoftonline.com/{tenantid}/v2.0";

    private static readonly DateTimeOffset Now = new(2030, 5, 1, 12, 0, 0, TimeSpan.Zero);

    private readonly RSA _rsa = RSA.Create(2048);
    private readonly JsonWebKey _signingKey;
    private readonly FakeTimeProvider _clock = new(Now);

    public MicrosoftIdTokenValidatorTests()
    {
        _signingKey = JsonWebKeyConverter.ConvertFromRSASecurityKey(new RsaSecurityKey(_rsa) { KeyId = "test-key" });
        // Keys of the common endpoint name the issuer they sign for, as a template.
        _signingKey.AdditionalData["issuer"] = IssuerTemplate;
    }

    public void Dispose() => _rsa.Dispose();

    [Fact]
    public async Task ValidateAsync_WithValidToken_ReturnsTheUser()
    {
        var token = CreateToken();

        var user = await CreateValidator().ValidateAsync(token, CancellationToken.None);

        user.Should().NotBeNull();
        user!.ExternalId.Should().Be("object-id-1");
        user.Email.Should().Be("ada@example.com");
        user.FirstName.Should().Be("Ada");
        user.LastName.Should().Be("Lovelace");
    }

    [Fact]
    public async Task ValidateAsync_WithTokenIssuedToAnotherApp_ReturnsNull()
    {
        var token = CreateToken(audience: "99999999-8888-7777-6666-555555555555");

        var user = await CreateValidator().ValidateAsync(token, CancellationToken.None);

        user.Should().BeNull();
    }

    [Fact]
    public async Task ValidateAsync_WithIssuerOfAnotherTenant_ReturnsNull()
    {
        var token = CreateToken(issuer: "https://login.microsoftonline.com/ffffffff-0000-0000-0000-000000000000/v2.0");

        var user = await CreateValidator().ValidateAsync(token, CancellationToken.None);

        user.Should().BeNull();
    }

    [Fact]
    public async Task ValidateAsync_WithExpiredToken_ReturnsNull()
    {
        var token = CreateToken();
        _clock.Advance(TimeSpan.FromHours(2));

        var user = await CreateValidator().ValidateAsync(token, CancellationToken.None);

        user.Should().BeNull();
    }

    [Fact]
    public async Task ValidateAsync_WithTokenSignedByUnknownKey_ReturnsNull()
    {
        using var otherRsa = RSA.Create(2048);
        var otherKey = new RsaSecurityKey(otherRsa) { KeyId = "test-key" };
        var token = CreateToken(signingKey: otherKey);

        var user = await CreateValidator().ValidateAsync(token, CancellationToken.None);

        user.Should().BeNull();
    }

    [Fact]
    public async Task ValidateAsync_WithPersonalAccountToken_UsesPreferredUsernameAndName()
    {
        var token = CreateToken(claims: new Dictionary<string, object>
        {
            ["oid"] = "00000000-0000-0000-1234-56789abcdef0",
            ["preferred_username"] = "grace@outlook.com",
            ["name"] = "Grace Hopper"
        });

        var user = await CreateValidator().ValidateAsync(token, CancellationToken.None);

        user.Should().Be(new Application.Models.Authentication.ExternalUserInfo(
            "00000000-0000-0000-1234-56789abcdef0", "grace@outlook.com", "Grace", "Hopper"));
    }

    [Fact]
    public async Task ValidateAsync_WithoutConfiguredClientId_ReturnsNull()
    {
        var token = CreateToken();

        var user = await CreateValidator(clientId: string.Empty).ValidateAsync(token, CancellationToken.None);

        user.Should().BeNull();
    }

    private MicrosoftIdTokenValidator CreateValidator(string clientId = ClientId)
    {
        var configuration = new OpenIdConnectConfiguration { Issuer = IssuerTemplate };
        configuration.JsonWebKeySet = new JsonWebKeySet();
        configuration.JsonWebKeySet.Keys.Add(_signingKey);
        configuration.SigningKeys.Add(_signingKey);

        return new MicrosoftIdTokenValidator(
            new StaticConfigurationManager<OpenIdConnectConfiguration>(configuration),
            Options.Create(new MicrosoftAuthSettings { ClientId = clientId }),
            _clock,
            NullLogger<MicrosoftIdTokenValidator>.Instance);
    }

    private string CreateToken(string audience = ClientId, string? issuer = null,
        Dictionary<string, object>? claims = null, SecurityKey? signingKey = null)
    {
        var payload = new Dictionary<string, object>
        {
            ["tid"] = TenantId
        };
        foreach (var (type, value) in claims ?? new Dictionary<string, object>
                 {
                     ["oid"] = "object-id-1",
                     ["email"] = "ada@example.com",
                     ["given_name"] = "Ada",
                     ["family_name"] = "Lovelace"
                 })
        {
            payload[type] = value;
        }

        return new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = issuer ?? $"https://login.microsoftonline.com/{TenantId}/v2.0",
            Audience = audience,
            IssuedAt = Now.UtcDateTime,
            NotBefore = Now.UtcDateTime,
            Expires = Now.UtcDateTime.AddHours(1),
            Claims = payload,
            SigningCredentials = new SigningCredentials(signingKey ?? _signingKey, SecurityAlgorithms.RsaSha256)
        });
    }
}
