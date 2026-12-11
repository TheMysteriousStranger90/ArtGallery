using ArtGallery.Application.Features.Authentication.Commands;
using ArtGallery.Application.Models.Authentication;
using ArtGallery.WebAPI.Errors;
using ArtGallery.WebAPI.Extensions;
using Asp.Versioning;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace ArtGallery.WebAPI.Controllers;

[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
[ApiVersion("1.0")]
[AllowAnonymous]
public class AccountController(IMediator mediator) : ControllerBase
{

    /// <summary>
    /// Registers a new user
    /// </summary>
    /// <param name="command">User registration details</param>
    /// <param name="cancellationToken">Cancels the request</param>
    /// <response code="200">Returns the newly registered user data with token</response>
    /// <response code="400">If the registration data is invalid</response>
    /// <response code="409">If the email is already registered</response>
    /// <response code="429">Too many requests</response>
    [HttpPost("register")]
    [EnableRateLimiting(RateLimitingExtensions.RegistrationPolicy)]
    [ProducesResponseType(typeof(RegistrationResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(HttpValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    public async Task<ActionResult<RegistrationResponse>> RegisterAsync([FromBody] RegisterCommand command,
        CancellationToken cancellationToken = default)
    {
        var response = await mediator.Send(command, cancellationToken);

        return response.Success ? Ok(response) : ProblemResults.From(response);
    }

    /// <summary>
    /// Authenticates a user and returns a JWT token
    /// </summary>
    /// <param name="command">User credentials</param>
    /// <param name="cancellationToken">Cancels the request</param>
    /// <response code="200">Returns the user data with access token</response>
    /// <response code="401">If authentication fails</response>
    /// <response code="429">Too many requests</response>
    [HttpPost("authenticate")]
    [EnableRateLimiting(RateLimitingExtensions.AuthenticationPolicy)]
    [ProducesResponseType(typeof(AuthenticationResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(HttpValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public async Task<ActionResult<AuthenticationResponse>> AuthenticateAsync(
        [FromBody] AuthenticateCommand command, CancellationToken cancellationToken = default)
    {
        var response = await mediator.Send(command, cancellationToken);

        return response.Success ? Ok(response) : ProblemResults.From(response);
    }

    /// <summary>
    /// Authenticates a user with a Microsoft ID token
    /// </summary>
    /// <remarks>
    /// Send the ID token MSAL returns at sign-in (<c>idToken</c>). It must be issued to this app's client id
    /// (<c>MicrosoftAuth:ClientId</c>). A Microsoft account is never linked to an existing
    /// local account by email: when the email is already registered, the call returns 409.
    /// </remarks>
    /// <param name="request">Microsoft authentication request</param>
    /// <param name="cancellationToken">Request cancellation</param>
    /// <response code="200">Returns the user data with access token</response>
    /// <response code="400">If the request is invalid</response>
    /// <response code="401">If the ID token is not valid for this application</response>
    /// <response code="409">If the email already belongs to a local account</response>
    /// <response code="429">Too many requests</response>
    [HttpPost("microsoft-auth")]
    [EnableRateLimiting(RateLimitingExtensions.AuthenticationPolicy)]
    [ProducesResponseType(typeof(ExternalAuthResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(HttpValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    public async Task<ActionResult<ExternalAuthResponse>> MicrosoftAuthAsync(
        [FromBody] ExternalAuthRequest request, CancellationToken cancellationToken)
    {
        var command = new ExternalAuthCommand { Provider = request.Provider, IdToken = request.IdToken };

        var response = await mediator.Send(command, cancellationToken);

        return response.Success ? Ok(response) : ProblemResults.From(response);
    }

    /// <summary>
    /// Get external authentication providers
    /// </summary>
    /// <response code="200">Returns available external providers</response>
    [HttpGet("external-providers")]
    [ProducesResponseType(typeof(string[]), StatusCodes.Status200OK)]
    public ActionResult<string[]> GetExternalProviders()
    {
        var providers = new[] { "Microsoft" };
        return Ok(providers);
    }
}
