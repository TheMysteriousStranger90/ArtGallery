using System.Security.Claims;

namespace ArtGallery.WebAPI.Extensions;

public static class ClaimsPrincipalExtensions
{
    /// <summary>
    /// Custom claim with the user id that the API's JWTs carry next to the standard <c>nameid</c> claim.
    /// </summary>
    public const string UserIdClaimType = "uid";

    /// <summary>
    /// Returns the id of the signed-in user: the <see cref="ClaimTypes.NameIdentifier"/> claim, or the
    /// <c>uid</c> claim when the name identifier is missing. This is the only place that decides which
    /// claim identifies the caller.
    /// </summary>
    public static string? GetUserId(this ClaimsPrincipal? user)
    {
        return user?.FindFirstValue(ClaimTypes.NameIdentifier)
               ?? user?.FindFirstValue(UserIdClaimType);
    }
}
