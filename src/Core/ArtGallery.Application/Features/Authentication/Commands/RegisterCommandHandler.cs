using ArtGallery.Application.Contracts.Identity;
using ArtGallery.Application.Models.Authentication;
using ArtGallery.Domain.Entities;
using ArtGallery.Application.Responses;
using MediatR;
using Microsoft.Extensions.Logging;

namespace ArtGallery.Application.Features.Authentication.Commands;

public class RegisterCommandHandler : IRequestHandler<RegisterCommand, RegistrationResponse>
{
    private readonly IUserManagerService _userManagerService;
    private readonly IMediator _mediator;
    private readonly ILogger<RegisterCommandHandler> _logger;

    public RegisterCommandHandler(
        IUserManagerService userManagerService,
        IMediator mediator,
        ILogger<RegisterCommandHandler> logger)
    {
        _userManagerService = userManagerService;
        _mediator = mediator;
        _logger = logger;
    }

    public async Task<RegistrationResponse> Handle(RegisterCommand request, CancellationToken cancellationToken)
    {
        var response = new RegistrationResponse();

        var validationResult = await new RegisterCommandValidator().ValidateAsync(request, cancellationToken);
        if (!validationResult.IsValid)
        {
            return response.ValidationFailed(validationResult.Errors.Select(e => e.ErrorMessage));
        }

        if (await _userManagerService.UserManager.FindByEmailAsync(request.Email!) != null)
        {
            _logger.LogWarning("Registration failed: the email is already registered");
            return response.Conflict(ErrorCodes.EmailTaken, "An account with this email already exists.");
        }

        var user = new ApplicationUser
        {
            Email = request.Email!.ToLowerInvariant(),
            FirstName = request.FirstName!,
            LastName = request.LastName!,
            UserName = await GenerateUniqueUsernameAsync(request.FirstName!, request.LastName!),
            EmailConfirmed = true
        };

        if (!await _userManagerService.CreateUserAsync(user, request.Password!))
        {
            _logger.LogError("Registration failed: the user could not be created");
            return response.BadRequest(ErrorCodes.RegistrationFailed,
                "The account could not be created. Please check your information and try again.");
        }

        await _userManagerService.AddUserToRoleAsync(user, "User");

        var authResponse = await _mediator.Send(
            new AuthenticateCommand { Email = request.Email, Password = request.Password }, cancellationToken);
        if (!authResponse.Success)
        {
            throw new InvalidOperationException($"The newly registered user {user.Id} could not sign in.");
        }

        _logger.LogInformation("User {UserId} registered", user.Id);

        response.Id = user.Id;
        response.Token = authResponse.Token;
        response.Email = user.Email!;
        response.UserName = user.UserName!;
        return response;
    }

    private async Task<string> GenerateUniqueUsernameAsync(string firstName, string lastName)
    {
        string baseUsername = $"{firstName}{lastName}";
        string uniqueUsername;
        int attempts = 0;

        do
        {
            uniqueUsername = $"{baseUsername}{Random.Shared.Next(100, 999)}".ToLowerInvariant();
            attempts++;

            if (attempts > 10)
            {
                _logger.LogError("Unable to generate a unique username after 10 attempts");
                throw new InvalidOperationException("Unable to generate a unique username.");
            }
        } while (await _userManagerService.UserExistsAsync(uniqueUsername));

        return uniqueUsername;
    }
}
