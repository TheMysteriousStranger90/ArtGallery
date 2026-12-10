using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using ArtGallery.Application.Contracts.Identity;
using ArtGallery.Application.Helpers;
using ArtGallery.Domain.Entities;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace ArtGallery.Identity.Services;

public sealed class JwtTokenService(
    IUserManagerService userManagerService,
    IOptions<JwtSettings> jwtSettings,
    TimeProvider timeProvider) : IJwtTokenService
{
    public async Task<string> CreateTokenAsync(ApplicationUser user)
    {
        var settings = jwtSettings.Value;
        var storedClaims = await userManagerService.UserManager.GetClaimsAsync(user);
        var roles = await userManagerService.GetUserRolesAsync(user);

        List<Claim> claims =
        [
            new(JwtRegisteredClaimNames.UniqueName, user.UserName!),
            new(JwtRegisteredClaimNames.NameId, user.Id),
            new(JwtRegisteredClaimNames.Email, user.Email!),
            new("uid", user.Id),
            new("first_name", user.FirstName),
            new("last_name", user.LastName),
            .. storedClaims,
            // Both forms: ClaimTypes.Role for [Authorize(Roles)], "roles" for the client.
            .. roles.SelectMany(role => new[] { new Claim(ClaimTypes.Role, role), new Claim("roles", role) })
        ];

        var signingCredentials = new SigningCredentials(
            new SymmetricSecurityKey(Encoding.UTF8.GetBytes(settings.Key)), SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: settings.Issuer,
            audience: settings.Audience,
            claims: claims,
            expires: timeProvider.GetUtcNow().UtcDateTime.AddMinutes(settings.DurationInMinutes),
            signingCredentials: signingCredentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
