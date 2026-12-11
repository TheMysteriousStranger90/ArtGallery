using ArtGallery.Application.DTOs;
using ArtGallery.Application.Features.Artists.Commands;
using ArtGallery.Application.Features.Artists.Queries;
using ArtGallery.Application.Helpers;
using ArtGallery.WebAPI.Caching;
using ArtGallery.WebAPI.Errors;
using ArtGallery.WebAPI.Extensions;
using Asp.Versioning;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Hybrid;

namespace ArtGallery.WebAPI.Controllers;

[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
[ApiVersion("1.0")]
public class ArtistsController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly ILogger<ArtistsController> _logger;
    private readonly HybridCache _cache;

    public ArtistsController(IMediator mediator, ILogger<ArtistsController> logger, HybridCache cache)
    {
        _mediator = mediator;
        _logger = logger;
        _cache = cache;
    }

    /// <summary>
    /// Get a paginated list of artists with filtering and sorting options
    /// </summary>
    /// <param name="pageIndex">Page number (starts from 1)</param>
    /// <param name="pageSize">Number of items per page</param>
    /// <param name="search">Search term for artist name</param>
    /// <param name="nationality">Filter by nationality</param>
    /// <param name="sort">Sort field (e.g. lastName, firstName, birthDate)</param>
    /// <param name="cancellationToken">Cancels the request</param>
    /// <returns>Paginated list of artists</returns>
    [HttpGet]
    [AllowAnonymous]
    [ProducesResponseType(typeof(Pagination<ArtistDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<Pagination<ArtistDto>>> GetArtists(
        [FromQuery] int pageIndex = 1,
        [FromQuery] int pageSize = 10,
        [FromQuery] string search = "",
        [FromQuery] string nationality = "",
        [FromQuery] string sort = "lastName", CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Getting artists list with pageIndex: {PageIndex}, pageSize: {PageSize}, " +
                               "search: {Search}, nationality: {Nationality}, sort: {Sort}",
            pageIndex, pageSize, search, nationality, sort);

        var query = new GetArtistsListQuery
        {
            PageIndex = pageIndex,
            PageSize = pageSize,
            Search = search,
            Nationality = nationality,
            Sort = sort
        };

        var result = await _mediator.Send(query, cancellationToken);
        return Ok(result);
    }

    /// <summary>
    /// Get a specific artist by ID
    /// </summary>
    /// <param name="id">Artist ID</param>
    /// <param name="cancellationToken">Cancels the request</param>
    /// <returns>Detailed information about the artist</returns>
    [HttpGet("{id}")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(ArtistDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ArtistDetailDto>> GetArtist(Guid id, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Getting artist details for ID: {ArtistId}", id);

        var result = await _mediator.Send(new GetArtistDetailQuery { Id = id }, cancellationToken);

        return result is null ? ProblemResults.NotFound($"Artist with ID {id} not found.") : Ok(result);
    }

    /// <summary>
    /// Get all unique artist nationalities
    /// </summary>
    /// <returns>List of nationalities</returns>
    [HttpGet("nationalities")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(List<string>), StatusCodes.Status200OK)]
    public async Task<ActionResult<List<string>>> GetNationalities(CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Getting all artist nationalities");

        var query = new GetArtistNationalitiesQuery();
        var result = await _mediator.Send(query, cancellationToken);
        return Ok(result);
    }

    /// <summary>
    /// Create a new artist
    /// </summary>
    /// <param name="command">Artist information</param>
    /// <param name="cancellationToken">Cancels the request</param>
    /// <returns>Created artist information</returns>
    [HttpPost]
    [Authorize(Policy = "RequireAdminRole")]
    [ProducesResponseType(typeof(CreateArtistDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(HttpValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<CreateArtistDto>> CreateArtist([FromForm] CreateArtistCommand command,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Creating new artist: {FirstName} {LastName}",
            command.FirstName, command.LastName);

        var response = await _mediator.Send(command, cancellationToken);

        return response.Success
            ? CreatedAtAction(nameof(GetArtist), new { id = response.Artist!.Id }, response.Artist)
            : ProblemResults.From(response);
    }

    /// <summary>
    /// Update an existing artist
    /// </summary>
    /// <param name="artistId">Artist ID</param>
    /// <param name="command">Updated artist information</param>
    /// <param name="cancellationToken">Cancels the request</param>
    /// <returns>Updated artist information</returns>
    [HttpPut("{artistId}")]
    [Authorize(Policy = "RequireAdminRole")]
    [ProducesResponseType(typeof(ArtistDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(HttpValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<ArtistDto>> UpdateArtist(Guid artistId, [FromForm] UpdateArtistCommand command,
        CancellationToken cancellationToken = default)
    {
        if (artistId != command.Id)
        {
            return ProblemResults.BadRequest("The ID in the URL must match the ID in the request body.");
        }

        _logger.LogInformation("Updating artist with ID: {ArtistId}", artistId);

        var response = await _mediator.Send(command, cancellationToken);

        if (!response.Success)
        {
            return ProblemResults.From(response);
        }

        await InvalidatePaintingsCacheAsync();
        return Ok(response.Artist);
    }

    /// <summary>
    /// Delete an artist
    /// </summary>
    /// <param name="id">Artist ID to delete</param>
    /// <param name="cancellationToken">Cancels the request</param>
    /// <returns>Success message</returns>
    [HttpDelete("{id}")]
    [Authorize(Policy = "RequireAdminRole")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> DeleteArtist(Guid id, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Deleting artist with ID: {ArtistId}", id);

        var response = await _mediator.Send(new DeleteArtistCommand { Id = id }, cancellationToken);

        if (!response.Success)
        {
            return ProblemResults.From(response);
        }

        await InvalidatePaintingsCacheAsync();
        return Ok(new { message = response.Message });
    }

    /// <summary>
    /// Add an artist to the current user's favorites
    /// </summary>
    /// <param name="artistId">ID of the artist to add to favorites</param>
    /// <param name="cancellationToken">Cancels the request</param>
    /// <returns>Status of the operation</returns>
    [HttpPost("artists/{artistId}")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> AddArtistToFavorites(Guid artistId, CancellationToken cancellationToken = default)
    {
        var userId = User.GetUserId();
        _logger.LogInformation("Adding artist {ArtistId} to favorites for user {UserId}", artistId, userId);

        var result = await _mediator.Send(new AddArtistToFavoriteCommand { UserId = userId, ArtistId = artistId },
            cancellationToken);

        return result.Success
            ? Ok(new { isFavorite = result.IsFavorite, message = result.Message })
            : ProblemResults.From(result);
    }


    /// <summary>
    /// Get current user's favorite artists
    /// </summary>
    [HttpGet("artists")]
    [Authorize]
    [ProducesResponseType(typeof(UserFavoriteArtistsResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<UserFavoriteArtistsResponse>> GetFavoriteArtists(
        CancellationToken cancellationToken = default)
    {
        var userId = User.GetUserId();
        _logger.LogInformation("Getting favorite paintings for user {UserId}", userId);

        var query = new GetUserFavoriteArtistsQuery { UserId = userId };
        var result = await _mediator.Send(query, cancellationToken);

        return Ok(result);
    }

    /// <summary>
    /// Remove an artist from the current user's favorites
    /// </summary>
    /// <param name="artistId">ID of the artist to remove from favorites</param>
    /// <param name="cancellationToken">Cancels the request</param>
    [HttpDelete("artists/{artistId}", Name = "RemoveArtistFromFavorites")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> RemoveArtistFromFavorites(Guid artistId,
        CancellationToken cancellationToken = default)
    {
        var userId = User.GetUserId();
        _logger.LogInformation("Removing artist {ArtistId} from favorites for user {UserId}", artistId, userId);

        var result = await _mediator.Send(new RemoveArtistFromFavoriteCommand { UserId = userId, ArtistId = artistId },
            cancellationToken);

        return result.Success ? Ok(new { message = result.Message }) : ProblemResults.From(result);
    }

    /// <summary>
    /// Cached paintings show artist names and exhibitions: drop them after a successful write here.
    /// </summary>
    private async Task InvalidatePaintingsCacheAsync()
    {
        // Not the request token: the write has already happened, so the cache must follow it.
        await _cache.RemoveByTagAsync(CacheTags.Paintings, CancellationToken.None);
    }
}
