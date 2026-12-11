using ArtGallery.Application.Contracts;
using ArtGallery.Application.Contracts.Identity;
using ArtGallery.Application.Contracts.Persistence;
using ArtGallery.Application.DTOs;
using MediatR;
using Microsoft.Extensions.Logging;

namespace ArtGallery.Application.Features.Users.Queries;

public class GetCurrentUserQueryHandler : IRequestHandler<GetCurrentUserQuery, UserProfileDto?>
{
    private readonly IUserManagerService _userManagerService;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<GetCurrentUserQueryHandler> _logger;

    public GetCurrentUserQueryHandler(
        IUserManagerService userManagerService,
        IUnitOfWork unitOfWork,
        ILogger<GetCurrentUserQueryHandler> logger)
    {
        _userManagerService = userManagerService;
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<UserProfileDto?> Handle(GetCurrentUserQuery request, CancellationToken cancellationToken)
    {
        _logger.LogInformation("Retrieving current user profile for ID: {UserId}", request.UserId);

        if (string.IsNullOrEmpty(request.UserId))
        {
            return null;
        }

        var user = await _userManagerService.GetUserByIdAsync(request.UserId);
        if (user == null)
        {
            return null;
        }

        var roles = await _userManagerService.GetUserRolesAsync(user);
        var counts = await _unitOfWork.UserFavoritesRepository.CountFavoritesAsync([user.Id], cancellationToken);
        var favorites = counts.GetValueOrDefault(user.Id, FavoriteCounts.None);

        return new UserProfileDto
        {
            Id = user.Id,
            UserName = user.UserName,
            Email = user.Email,
            FirstName = user.FirstName,
            LastName = user.LastName,
            Created = user.Created,
            LastActive = user.LastActive,
            Roles = roles,
            FavoriteArtistsCount = favorites.Artists,
            FavoritePaintingsCount = favorites.Paintings
        };
    }
}
