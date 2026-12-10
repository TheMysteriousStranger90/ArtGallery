using ArtGallery.Application.Contracts.Identity;
using ArtGallery.Application.Responses;
using MediatR;
using Microsoft.Extensions.Logging;

namespace ArtGallery.Application.Features.Users.Commands;

public class AssignRoleCommandHandler : IRequestHandler<AssignRoleCommand, AssignRoleCommandResponse>
{
    private readonly IUserManagerService _userManagerService;
    private readonly ILogger<AssignRoleCommandHandler> _logger;

    public AssignRoleCommandHandler(
        IUserManagerService userManagerService,
        ILogger<AssignRoleCommandHandler> logger)
    {
        _userManagerService = userManagerService;
        _logger = logger;
    }

    public async Task<AssignRoleCommandResponse> Handle(AssignRoleCommand request, CancellationToken cancellationToken)
    {
        var response = new AssignRoleCommandResponse();

        var validationResult = await new AssignRoleCommandValidator().ValidateAsync(request, cancellationToken);
        if (!validationResult.IsValid)
        {
            return response.ValidationFailed(validationResult.Errors.Select(e => e.ErrorMessage));
        }

        _logger.LogInformation("Assigning role {RoleName} to user {UserId}", request.RoleName, request.UserId);

        if (!await _userManagerService.RoleExistsAsync(request.RoleName!))
        {
            return response.NotFound($"Role '{request.RoleName}' does not exist.");
        }

        var user = await _userManagerService.GetUserByIdAsync(request.UserId!);
        if (user == null)
        {
            return response.NotFound($"User with ID '{request.UserId}' not found.");
        }

        // Adding a role the user already has is not an error: the result is the same.
        await _userManagerService.AddUserToRoleAsync(user, request.RoleName!);

        response.Message = $"Role '{request.RoleName}' assigned successfully";
        response.Roles = await _userManagerService.GetUserRolesAsync(user);

        _logger.LogInformation("Role {RoleName} assigned to user {UserId}", request.RoleName, request.UserId);
        return response;
    }
}
