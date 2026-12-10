using ArtGallery.Application.DTOs;
using MediatR;

namespace ArtGallery.Application.Features.Users.Queries;

/// <summary>Returns the user with roles and favorites, or <c>null</c> when it does not exist.</summary>
public class GetUserByIdQuery : IRequest<UserDetailDto?>
{
    public string? Id { get; set; }
}
