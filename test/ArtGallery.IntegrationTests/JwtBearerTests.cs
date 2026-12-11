using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Security.Claims;
using System.Text;
using ArtGallery.IntegrationTests.Infrastructure;
using FluentAssertions;
using Microsoft.IdentityModel.Tokens;

namespace ArtGallery.IntegrationTests;

[Collection(ApiCollectionDefinition.Name)]
public sealed class JwtBearerTests(ArtGalleryApiFactory factory)
{
    [Fact]
    public async Task GetUsers_WithMalformedToken_ReturnsUnauthorizedWithoutExceptionDetails()
    {
        using var client = factory.CreateApiClient("not-a-jwt");

        using var response = await client.GetAsync("/api/users");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        var body = await response.Content.ReadAsStringAsync();
        body.Should().NotContainAny("Exception", "   at ");
    }

    [Fact]
    public async Task GetUsers_WithExpiredToken_ReturnsUnauthorizedWithoutExceptionDetails()
    {
        using var client = factory.CreateApiClient(CreateExpiredAdministratorToken());

        using var response = await client.GetAsync("/api/users");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        var body = await response.Content.ReadAsStringAsync();
        body.Should().NotContainAny("Exception", "   at ");
    }

    [Fact]
    public async Task GetPaintings_WithMalformedToken_StillServesAnonymousEndpoint()
    {
        using var client = factory.CreateApiClient("not-a-jwt");

        using var response = await client.GetAsync("/api/paintings?pageIndex=1&pageSize=1");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    private static string CreateExpiredAdministratorToken()
    {
        var signingKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(ArtGalleryApiFactory.JwtSigningKey));
        var now = DateTime.UtcNow;

        var token = new JwtSecurityToken(
            issuer: ArtGalleryApiFactory.JwtIssuer,
            audience: ArtGalleryApiFactory.JwtAudience,
            claims: [new Claim(ClaimTypes.Role, "Administrator"), new Claim("uid", Guid.NewGuid().ToString())],
            notBefore: now.AddHours(-2),
            expires: now.AddHours(-1),
            signingCredentials: new SigningCredentials(signingKey, SecurityAlgorithms.HmacSha256));

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
