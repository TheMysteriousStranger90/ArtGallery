using ArtGallery.Application.DTOs;
using ArtGallery.Application.Features.Paintings.Commands;
using ArtGallery.Application.Features.Paintings.Queries;
using ArtGallery.Application.Helpers;
using ArtGallery.Domain.Entities.Enums;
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
public class PaintingsController : ControllerBase
{
    // Every cached paintings entry carries this tag, so one call invalidates them all.
    private const string PaintingsCacheTag = CacheTags.Paintings;
    private static readonly string[] PaintingsCacheTags = [PaintingsCacheTag];

    private static readonly HybridCacheEntryOptions ListCacheOptions = new()
    {
        Expiration = TimeSpan.FromMinutes(5),
        LocalCacheExpiration = TimeSpan.FromMinutes(5)
    };

    private static readonly HybridCacheEntryOptions DetailCacheOptions = new()
    {
        Expiration = TimeSpan.FromMinutes(10),
        LocalCacheExpiration = TimeSpan.FromMinutes(10)
    };

    private readonly HybridCache _cache;
    private readonly IMediator _mediator;
    private readonly ILogger<PaintingsController> _logger;

    public PaintingsController(IMediator mediator, ILogger<PaintingsController> logger, HybridCache cache)
    {
        _mediator = mediator ?? throw new ArgumentNullException(nameof(mediator));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _cache = cache ?? throw new ArgumentNullException(nameof(cache));
    }

    /// <summary>
    /// Get a paginated list of paintings with filtering and sorting options
    /// </summary>
    [HttpGet]
    [AllowAnonymous]
    [ProducesResponseType(typeof(Pagination<PaintingDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<Pagination<PaintingDto>>> GetPaintings(
        [FromQuery] int pageIndex = 1,
        [FromQuery] int pageSize = 9,
        [FromQuery] string search = "",
        [FromQuery] Guid? artistId = null,
        [FromQuery] Guid? genreId = null,
        [FromQuery] Guid? museumId = null,
        [FromQuery] Guid? tagId = null,
        [FromQuery] PaintType? paintType = null,
        [FromQuery] int? fromYear = null,
        [FromQuery] int? toYear = null,
        [FromQuery] string sort = "title",
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation(
            "Getting paintings with filters: pageIndex={PageIndex}, pageSize={PageSize}, search={Search}, " +
            "artistId={ArtistId}, genreId={GenreId}, museumId={MuseumId}, tagId={TagId}, " +
            "paintType={PaintType}, fromYear={FromYear}, toYear={ToYear}, sort={Sort}",
            pageIndex, pageSize, search, artistId, genreId, museumId, tagId, paintType, fromYear, toYear,
            sort);

        var query = new GetPaintingsListQuery
        {
            PageIndex = pageIndex,
            PageSize = pageSize,
            Search = search,
            ArtistId = artistId,
            GenreId = genreId,
            MuseumId = museumId,
            TagId = tagId,
            PaintType = paintType,
            FromYear = fromYear,
            ToYear = toYear,
            Sort = sort
        };

        var cacheKey =
            $"{PaintingsCacheTag}:list:{pageIndex}:{pageSize}:{search}:{artistId}:{genreId}:{museumId}:{tagId}:{paintType}:{fromYear}:{toYear}:{sort}";

        // HybridCache runs the factory once per key even under concurrent requests (stampede protection).
        var paintingResult = await _cache.GetOrCreateAsync(cacheKey,
            async token =>
            {
                _logger.LogInformation("Paintings list is not cached; loading it from the database");
                return await _mediator.Send(query, token);
            },
            ListCacheOptions, PaintingsCacheTags, cancellationToken);

        return Ok(paintingResult);
    }

    /// <summary>
    /// Get every painting from the oldest to the newest, in short form
    /// </summary>
    [HttpGet("timeline")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(List<TimelinePaintingDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<List<TimelinePaintingDto>>> GetTimeline(
        CancellationToken cancellationToken = default)
    {
        var timeline = await _cache.GetOrCreateAsync($"{PaintingsCacheTag}:timeline",
            async token => await _mediator.Send(new GetPaintingsTimelineQuery(), token),
            ListCacheOptions, PaintingsCacheTags, cancellationToken);

        return Ok(timeline);
    }

    /// <summary>
    /// Get a specific painting by ID
    /// </summary>
    /// <param name="id">Painting ID</param>
    /// <param name="cancellationToken">Cancels the request</param>
    /// <returns>Detailed information about the painting</returns>
    [HttpGet("{id}")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(PaintingDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PaintingDetailDto>> GetPainting(Guid id,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Getting painting details for ID: {PaintingId}", id);

        var cacheKey = $"{PaintingsCacheTag}:detail:{id}";

        var paintingDetail = await _cache.GetOrCreateAsync(cacheKey,
            async token =>
            {
                _logger.LogInformation("Painting {PaintingId} is not cached; loading it from the database", id);
                return await _mediator.Send(new GetPaintingDetailQuery { Id = id }, token);
            },
            DetailCacheOptions, PaintingsCacheTags, cancellationToken);

        if (paintingDetail is null)
        {
            // A missing painting is not kept in the cache: it may be created later.
            await _cache.RemoveAsync(cacheKey, cancellationToken);
        }

        return paintingDetail is null
            ? ProblemResults.NotFound($"Painting with ID {id} not found.")
            : Ok(paintingDetail);
    }

    /// <summary>
    /// Get up to six similar paintings: by the same artist first, then of the same genre
    /// </summary>
    /// <param name="id">Painting ID</param>
    /// <param name="cancellationToken">Cancels the request</param>
    [HttpGet("{id:guid}/similar")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(List<PaintingDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<List<PaintingDto>>> GetSimilarPaintings(Guid id,
        CancellationToken cancellationToken = default)
    {
        var cacheKey = $"{PaintingsCacheTag}:similar:{id}";

        var similar = await _cache.GetOrCreateAsync(cacheKey,
            async token => await _mediator.Send(new GetSimilarPaintingsQuery(id), token),
            ListCacheOptions, PaintingsCacheTags, cancellationToken);

        if (similar is null)
        {
            // A missing painting is not kept in the cache: it may be created later.
            await _cache.RemoveAsync(cacheKey, cancellationToken);
            return ProblemResults.NotFound($"Painting with ID {id} not found.");
        }

        return Ok(similar);
    }

    /// <summary>
    /// Create a new painting
    /// </summary>
    /// <param name="command">Painting information</param>
    /// <param name="cancellationToken">Cancels the request</param>
    /// <returns>Created painting information</returns>
    [HttpPost]
    [Authorize(Policy = "RequireAdminRole")]
    [ProducesResponseType(typeof(PaintingDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(HttpValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<PaintingDto>> CreatePainting([FromForm] CreatePaintingCommand command,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Creating new painting: {Title} by artist ID {ArtistId}",
            command.Title, command.ArtistId);

        var response = await _mediator.Send(command, cancellationToken);

        if (!response.Success)
        {
            return ProblemResults.From(response);
        }

        await InvalidatePaintingsCacheAsync();

        return CreatedAtAction(
            nameof(GetPainting),
            new { id = response.Painting!.Id },
            response.Painting
        );
    }

    /// <summary>
    /// Update an existing painting
    /// </summary>
    /// <param name="paintingId">Painting ID</param>
    /// <param name="command">Updated painting information</param>
    /// <param name="cancellationToken">Cancels the request</param>
    /// <returns>Updated painting information</returns>
    [HttpPut("{paintingId}")]
    [Authorize(Policy = "RequireAdminRole")]
    [ProducesResponseType(typeof(PaintingDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(HttpValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<PaintingDto>> UpdatePainting(Guid paintingId,
        [FromForm] UpdatePaintingCommand command, CancellationToken cancellationToken = default)
    {
        if (paintingId != command.Id)
        {
            return ProblemResults.BadRequest("The ID in the URL must match the ID in the request body.");
        }

        _logger.LogInformation("Updating painting with ID: {PaintingId}", paintingId);

        var response = await _mediator.Send(command, cancellationToken);

        if (!response.Success)
        {
            return ProblemResults.From(response);
        }

        await InvalidatePaintingsCacheAsync();

        return Ok(response.Painting);
    }

    /// <summary>
    /// Delete a painting
    /// </summary>
    /// <param name="id">Painting ID to delete</param>
    /// <param name="cancellationToken">Cancels the request</param>
    /// <returns>Success message</returns>
    [HttpDelete("{id}")]
    [Authorize(Policy = "RequireAdminRole")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> DeletePainting(Guid id, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Deleting painting with ID: {PaintingId}", id);

        var command = new DeletePaintingCommand { Id = id };
        var response = await _mediator.Send(command, cancellationToken);

        if (!response.Success)
        {
            return ProblemResults.From(response);
        }

        await InvalidatePaintingsCacheAsync();

        return Ok(new { message = response.Message });
    }

    /// <summary>
    /// Add a painting to the current user's favorites
    /// </summary>
    /// <param name="paintingId">ID of the painting to add to favorites</param>
    /// <param name="cancellationToken">Cancels the request</param>
    /// <returns>Status of the operation</returns>
    [HttpPost("paintings/{paintingId}")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> AddPaintingToFavorites(Guid paintingId,
        CancellationToken cancellationToken = default)
    {
        var userId = User.GetUserId();
        _logger.LogInformation("Adding painting {PaintingId} to favorites for user {UserId}", paintingId, userId);

        var command = new AddPaintingToFavoriteCommand { UserId = userId, PaintingId = paintingId };

        var result = await _mediator.Send(command, cancellationToken);

        if (!result.Success)
        {
            return ProblemResults.From(result);
        }

        return Ok(new { isFavorite = result.IsFavorite, message = result.Message });
    }


    /// <summary>
    /// Get current user's favorite paintings
    /// </summary>
    [HttpGet("paintings")]
    [Authorize]
    [ProducesResponseType(typeof(UserFavoritePaintingsResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<UserFavoritePaintingsResponse>> GetFavoritePaintings(
        CancellationToken cancellationToken = default)
    {
        var userId = User.GetUserId();
        _logger.LogInformation("Getting favorite paintings for user {UserId}", userId);

        var query = new GetUserFavoritePaintingsQuery { UserId = userId };
        var result = await _mediator.Send(query, cancellationToken);

        return Ok(result);
    }
    /// <summary>
    /// Remove a painting from the current user's favorites
    /// </summary>
    /// <param name="paintingId">ID of the painting to remove from favorites</param>
    /// <param name="cancellationToken">Cancels the request</param>
    [HttpDelete("paintings/{paintingId}", Name = "RemovePaintingFromFavorites")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> RemovePaintingFromFavorites(Guid paintingId,
        CancellationToken cancellationToken = default)
    {
        var userId = User.GetUserId();
        _logger.LogInformation("Removing painting {PaintingId} from favorites for user {UserId}", paintingId, userId);

        var command = new RemovePaintingFromFavoriteCommand { UserId = userId, PaintingId = paintingId };
        var result = await _mediator.Send(command, cancellationToken);

        if (!result.Success)
        {
            return ProblemResults.From(result);
        }

        return Ok(new { message = result.Message });
    }


    /// <summary>
    /// Invalidates every cached paintings list and painting detail.
    /// </summary>
    private async Task InvalidatePaintingsCacheAsync()
    {
        // Not tied to the request token: the write has already happened, so the cache must follow it.
        await _cache.RemoveByTagAsync(PaintingsCacheTag, CancellationToken.None);
        _logger.LogInformation("Invalidated the paintings cache");
    }
}

