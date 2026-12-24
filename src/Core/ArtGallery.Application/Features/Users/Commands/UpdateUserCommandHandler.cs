using ArtGallery.Application.Contracts.Identity;
using ArtGallery.Application.Responses;
using MediatR;
using Microsoft.Extensions.Logging;

namespace ArtGallery.Application.Features.Users.Commands;

public class UpdateUserCommandHandler : IRequestHandler<UpdateUserCommand, UpdateUserCommandResponse>
{
    private readonly IUserManagerService _userManagerService;
    private readonly ILogger<UpdateUserCommandHandler> _logger;

    public UpdateUserCommandHandler(
        IUserManagerService userManagerService,
        ILogger<UpdateUserCommandHandler> logger)
    {
        _userManagerService = userManagerService;
        _logger = logger;
    }

    public async Task<UpdateUserCommandResponse> Handle(UpdateUserCommand request,
        CancellationToken cancellationToken)
    {
        var response = new UpdateUserCommandResponse();

        var validationResult = await new UpdateUserCommandValidator().ValidateAsync(request, cancellationToken);
        if (!validationResult.IsValid)
        {
            return response.ValidationFailed(validationResult.Errors.Select(e => e.ErrorMessage));
        }

        _logger.LogInformation("Updating user with ID: {UserId}", request.Id);

        var user = await _userManagerService.GetUserByIdAsync(request.Id!);
        if (user == null)
        {
            return response.NotFound($"User with ID '{request.Id}' not found.");
        }

        var emailOwner = await _userManagerService.UserManager.FindByEmailAsync(request.Email!);
        if (emailOwner != null && emailOwner.Id != user.Id)
        {
            return response.Conflict(ErrorCodes.EmailTaken, "Another account already uses this email.");
        }

        user.FirstName = request.FirstName!;
        user.LastName = request.LastName!;
        user.Email = request.Email!;
        user.UserName = request.UserName!;

        // Identity rejects, for example, a user name that another account already uses.
        var updated = await _userManagerService.UserManager.UpdateAsync(user);
        if (!updated.Succeeded)
        {
            return response.ValidationFailed(updated.Errors.Select(error => error.Description));
        }

        response.Message = "User updated successfully";
        _logger.LogInformation("User {UserId} updated successfully", request.Id);
        return response;
    }
}
