using ArtGallery.Application.DTOs;
using MediatR;

namespace ArtGallery.Application.Features.Users.Queries;

/// <summary>Returns the caller's profile, or <c>null</c> when the user does not exist.</summary>
public class GetCurrentUserQuery : IRequest<UserProfileDto?>
{
    public string? UserId { get; set; }
}
