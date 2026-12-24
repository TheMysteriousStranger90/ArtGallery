using ArtGallery.Application.DTOs;
using ArtGallery.Application.Features.Users.Commands;
using ArtGallery.Application.Features.Users.Queries;
using ArtGallery.Application.Models.Users;
using ArtGallery.WebAPI.Errors;
using ArtGallery.WebAPI.Extensions;
using Asp.Versioning;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ArtGallery.WebAPI.Controllers;

[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
[ApiVersion("1.0")]
public class UsersController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly ILogger<UsersController> _logger;

    public UsersController(IMediator mediator, ILogger<UsersController> logger)
    {
        _mediator = mediator;
        _logger = logger;
    }

    /// <summary>
    /// Admin only - Returns list of all registered users
    /// </summary>
    [Authorize(Policy = "RequireAdminRole")]
    [HttpGet]
    [ProducesResponseType(typeof(IEnumerable<UserDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<IEnumerable<UserDto>>> GetAllUsers(CancellationToken cancellationToken = default)
    {
        var adminId = User.GetUserId();
        _logger.LogInformation("Admin {AdminId} requesting all users", adminId);

        var query = new GetAllUsersQuery();
        var result = await _mediator.Send(query, cancellationToken);

        return Ok(result);
    }

    /// <summary>
    /// Admin only - Get user details by ID
    /// </summary>
    [Authorize(Policy = "RequireAdminRole")]
    [HttpGet("{id}")]
    [ProducesResponseType(typeof(UserDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<UserDetailDto>> GetUserById(string id, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Requesting user details for ID: {UserId}", id);

        var result = await _mediator.Send(new GetUserByIdQuery { Id = id }, cancellationToken);

        return result is null ? ProblemResults.NotFound($"User with ID '{id}' not found.") : Ok(result);
    }

    /// <summary>
    /// Get current user profile
    /// </summary>
    [Authorize]
    [HttpGet("me")]
    [ProducesResponseType(typeof(UserProfileDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<UserProfileDto>> GetCurrentUser(CancellationToken cancellationToken = default)
    {
        var userId = User.GetUserId();
        _logger.LogInformation("User {UserId} requesting their profile", userId);

        var result = await _mediator.Send(new GetCurrentUserQuery { UserId = userId }, cancellationToken);

        return result is null ? ProblemResults.NotFound("User not found.") : Ok(result);
    }

    /// <summary>
    /// Admin only - Update user details
    /// </summary>
    [Authorize(Policy = "RequireAdminRole")]
    [HttpPut("{id}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(HttpValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> UpdateUser(string id, [FromBody] UpdateUserRequest request,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Updating user with ID: {UserId}", id);

        var command = new UpdateUserCommand
        {
            Id = id,
            FirstName = request.FirstName,
            LastName = request.LastName,
            Email = request.Email,
            UserName = request.UserName
        };

        var result = await _mediator.Send(command, cancellationToken);

        if (!result.Success)
        {
            return ProblemResults.From(result);
        }

        return Ok(new { message = result.Message });
    }

    /// <summary>
    /// Admin only - Assign role to user
    /// </summary>
    [Authorize(Policy = "RequireAdminRole")]
    [HttpPost("{id}/roles")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(HttpValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> AssignRoleToUser(string id, [FromBody] AssignRoleRequest request,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Assigning role {RoleName} to user {UserId}", request.RoleName, id);

        var command = new AssignRoleCommand { UserId = id, RoleName = request.RoleName };

        var result = await _mediator.Send(command, cancellationToken);

        if (!result.Success)
        {
            return ProblemResults.From(result);
        }

        return Ok(new { message = result.Message, roles = result.Roles });
    }

    /// <summary>
    /// Admin only - Remove role from user
    /// </summary>
    [Authorize(Policy = "RequireAdminRole")]
    [HttpDelete("{id}/roles/{roleName}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(HttpValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> RemoveRoleFromUser(string id, string roleName,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Removing role {RoleName} from user {UserId}", roleName, id);

        var command = new RemoveRoleCommand { UserId = id, RoleName = roleName };

        var result = await _mediator.Send(command, cancellationToken);

        if (!result.Success)
        {
            return ProblemResults.From(result);
        }

        return Ok(new { message = result.Message, roles = result.Roles });
    }
}
