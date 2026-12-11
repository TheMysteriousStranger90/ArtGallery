using ArtGallery.Application.Contracts.Identity;
using ArtGallery.Application.Models.Authentication;
using ArtGallery.Application.Responses;
using MediatR;
using Microsoft.Extensions.Logging;

namespace ArtGallery.Application.Features.Authentication.Commands;

public class AuthenticateCommandHandler : IRequestHandler<AuthenticateCommand, AuthenticationResponse>
{
    private readonly IUserManagerService _userManagerService;
    private readonly IJwtTokenService _jwtTokenService;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<AuthenticateCommandHandler> _logger;

    public AuthenticateCommandHandler(
        IUserManagerService userManagerService,
        IJwtTokenService jwtTokenService,
        TimeProvider timeProvider,
        ILogger<AuthenticateCommandHandler> logger)
    {
        _userManagerService = userManagerService;
        _jwtTokenService = jwtTokenService;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    public async Task<AuthenticationResponse> Handle(AuthenticateCommand request, CancellationToken cancellationToken)
    {
        var response = new AuthenticationResponse();

        var validationResult = await new AuthenticateCommandValidator().ValidateAsync(request, cancellationToken);
        if (!validationResult.IsValid)
        {
            return response.ValidationFailed(validationResult.Errors.Select(e => e.ErrorMessage));
        }

        var user = await _userManagerService.UserManager.FindByEmailAsync(request.Email!);
        if (user == null)
        {
            _logger.LogWarning("Authentication failed: no user with the given email");
            return response.Unauthorized("Invalid credentials");
        }

        var isPasswordValid = await _userManagerService.UserManager.CheckPasswordAsync(user, request.Password!);
        if (!isPasswordValid)
        {
            _logger.LogWarning("Authentication failed: invalid password for user {UserId}", user.Id);
            return response.Unauthorized("Invalid credentials");
        }

        var jwtToken = await _jwtTokenService.CreateTokenAsync(user);

        user.LastActive = _timeProvider.GetUtcNow().UtcDateTime;
        await _userManagerService.UserManager.UpdateAsync(user);

        _logger.LogInformation("User {UserId} authenticated", user.Id);

        response.Id = user.Id;
        response.Token = jwtToken;
        response.Email = user.Email!;
        response.UserName = user.UserName!;
        return response;
    }
}
