using ArtGallery.Application.Contracts.Identity;
using ArtGallery.Application.Responses;
using MediatR;
using Microsoft.Extensions.Logging;

namespace ArtGallery.Application.Features.Users.Commands;

public class RemoveRoleCommandHandler : IRequestHandler<RemoveRoleCommand, RemoveRoleCommandResponse>
{
    private readonly IUserManagerService _userManagerService;
    private readonly ILogger<RemoveRoleCommandHandler> _logger;

    public RemoveRoleCommandHandler(
        IUserManagerService userManagerService,
        ILogger<RemoveRoleCommandHandler> logger)
    {
        _userManagerService = userManagerService;
        _logger = logger;
    }

    public async Task<RemoveRoleCommandResponse> Handle(RemoveRoleCommand request, CancellationToken cancellationToken)
    {
        var response = new RemoveRoleCommandResponse();

        var validationResult = await new RemoveRoleCommandValidator().ValidateAsync(request, cancellationToken);
        if (!validationResult.IsValid)
        {
            return response.ValidationFailed(validationResult.Errors.Select(e => e.ErrorMessage));
        }

        _logger.LogInformation("Removing role {RoleName} from user {UserId}", request.RoleName, request.UserId);

        var user = await _userManagerService.GetUserByIdAsync(request.UserId!);
        if (user == null)
        {
            return response.NotFound($"User with ID '{request.UserId}' not found.");
        }

        var userManager = _userManagerService.UserManager;
        if (!await userManager.IsInRoleAsync(user, request.RoleName!))
        {
            return response.NotFound($"The user does not have the role '{request.RoleName}'.",
                ErrorCodes.RoleNotAssigned);
        }

        var removed = await userManager.RemoveFromRoleAsync(user, request.RoleName!);
        if (!removed.Succeeded)
        {
            throw new InvalidOperationException(
                $"Removing role '{request.RoleName}' from user {request.UserId} failed: "
                + string.Join("; ", removed.Errors.Select(error => error.Code)));
        }

        response.Message = $"Role '{request.RoleName}' removed successfully";
        response.Roles = await _userManagerService.GetUserRolesAsync(user);

        _logger.LogInformation("Role {RoleName} removed from user {UserId}", request.RoleName, request.UserId);
        return response;
    }
}
