using ArtGallery.Domain.Entities;

namespace ArtGallery.Application.Contracts.Identity;

/// <summary>
/// Issues the API's access tokens: a JWT signed with <c>JwtSettings:Key</c> that carries the user's
/// identity, stored claims and roles, and expires <c>JwtSettings:DurationInMinutes</c> after issue.
/// </summary>
public interface IJwtTokenService
{
    Task<string> CreateTokenAsync(ApplicationUser user);
}
