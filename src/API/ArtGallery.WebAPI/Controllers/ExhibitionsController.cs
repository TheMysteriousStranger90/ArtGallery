using System.Text;
using ArtGallery.Application.DTOs;
using ArtGallery.Application.Features.Exhibitions.Commands;
using ArtGallery.Application.Features.Exhibitions.Queries;
using ArtGallery.Application.Models;
using ArtGallery.WebAPI.Caching;
using ArtGallery.WebAPI.Errors;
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
public class ExhibitionsController : ControllerBase
{
    private const string CalendarContentType = "text/calendar";

    private readonly IMediator _mediator;
    private readonly ILogger<ExhibitionsController> _logger;
    private readonly HybridCache _cache;

    public ExhibitionsController(IMediator mediator, ILogger<ExhibitionsController> logger, HybridCache cache)
    {
        _mediator = mediator;
        _logger = logger;
        _cache = cache;
    }

    /// <summary>
    /// Get all exhibitions with optional museum filter
    /// </summary>
    /// <param name="museumId">Optional filter by museum ID</param>
    /// <param name="cancellationToken">Cancels the request</param>
    /// <returns>List of exhibitions</returns>
    [HttpGet]
    [AllowAnonymous]
    [ProducesResponseType(typeof(List<ExhibitionDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<List<ExhibitionDto>>> GetExhibitions([FromQuery] Guid? museumId = null,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Getting all exhibitions with museumId filter: {MuseumId}", museumId);

        var query = new GetExhibitionsListQuery { MuseumId = museumId };
        var result = await _mediator.Send(query, cancellationToken);

        return Ok(result);
    }

    /// <summary>
    /// Get current ongoing exhibitions
    /// </summary>
    /// <returns>List of current exhibitions</returns>
    [HttpGet("current")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(List<ExhibitionDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<List<ExhibitionDto>>> GetCurrentExhibitions(
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Getting current exhibitions");

        var query = new GetCurrentExhibitionsQuery();
        var result = await _mediator.Send(query, cancellationToken);

        return Ok(result);
    }

    /// <summary>
    /// Get past exhibitions that have already ended
    /// </summary>
    /// <returns>List of past exhibitions</returns>
    [HttpGet("past")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(List<ExhibitionDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<List<ExhibitionDto>>> GetPastExhibitions(
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Getting past exhibitions");

        var query = new GetPastExhibitionsQuery();
        var result = await _mediator.Send(query, cancellationToken);

        return Ok(result);
    }

    /// <summary>
    /// Get upcoming exhibitions that haven't started yet
    /// </summary>
    /// <returns>List of upcoming exhibitions</returns>
    [HttpGet("upcoming")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(List<ExhibitionDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<List<ExhibitionDto>>> GetUpcomingExhibitions(
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Getting upcoming exhibitions");

        var query = new GetUpcomingExhibitionsQuery();
        var result = await _mediator.Send(query, cancellationToken);

        return Ok(result);
    }

    /// <summary>
    /// Get the current and upcoming exhibitions as an iCalendar file; calendar apps can subscribe to its address
    /// </summary>
    /// <param name="cancellationToken">Cancels the request</param>
    [HttpGet("calendar.ics", Name = "GetExhibitionsCalendar")]
    [AllowAnonymous]
    [Produces(CalendarContentType)]
    [ProducesResponseType(typeof(FileContentResult), StatusCodes.Status200OK, CalendarContentType)]
    public async Task<IActionResult> GetCalendar(CancellationToken cancellationToken = default) =>
        CalendarFile((await _mediator.Send(new GetExhibitionsCalendarQuery(), cancellationToken))!);

    /// <summary>
    /// Get one exhibition as an iCalendar file
    /// </summary>
    /// <param name="id">Exhibition ID</param>
    /// <param name="cancellationToken">Cancels the request</param>
    [HttpGet("{id:guid}/calendar.ics", Name = "GetExhibitionCalendar")]
    [AllowAnonymous]
    [Produces(CalendarContentType)]
    [ProducesResponseType(typeof(FileContentResult), StatusCodes.Status200OK, CalendarContentType)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetExhibitionCalendar(Guid id, CancellationToken cancellationToken = default)
    {
        var file = await _mediator.Send(new GetExhibitionsCalendarQuery(id), cancellationToken);

        return file is null ? ProblemResults.NotFound($"Exhibition with ID {id} not found.") : CalendarFile(file);
    }

    /// <summary>
    /// Get details of a specific exhibition
    /// </summary>
    /// <param name="id">Exhibition ID</param>
    /// <param name="cancellationToken">Cancels the request</param>
    /// <returns>Exhibition details with associated paintings</returns>
    [HttpGet("{id}")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(ExhibitionDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ExhibitionDetailDto>> GetExhibitionById(Guid id,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Getting exhibition details for ID: {ExhibitionId}", id);

        var result = await _mediator.Send(new GetExhibitionDetailQuery { Id = id }, cancellationToken);

        return result is null ? ProblemResults.NotFound($"Exhibition with ID {id} not found.") : Ok(result);
    }

    /// <summary>
    /// Create a new exhibition
    /// </summary>
    /// <param name="command">Exhibition data</param>
    /// <param name="cancellationToken">Cancels the request</param>
    /// <returns>Created exhibition details</returns>
    [HttpPost]
    [Authorize(Policy = "RequireAdminRole")]
    [ProducesResponseType(typeof(ExhibitionDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(HttpValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<ExhibitionDto>> CreateExhibition([FromBody] CreateExhibitionCommand command,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Creating new exhibition: {Title}", command.Title);

        var response = await _mediator.Send(command, cancellationToken);

        if (!response.Success)
        {
            return ProblemResults.From(response);
        }

        // A new exhibition may already list paintings.
        await InvalidatePaintingsCacheAsync();
        return CreatedAtAction(nameof(GetExhibitionById), new { id = response.Exhibition!.Id }, response.Exhibition);
    }

    /// <summary>
    /// Update an existing exhibition
    /// </summary>
    /// <param name="id">Exhibition ID</param>
    /// <param name="command">Updated exhibition data</param>
    /// <param name="cancellationToken">Cancels the request</param>
    /// <returns>Updated exhibition details</returns>
    [HttpPut("{id}")]
    [Authorize(Policy = "RequireAdminRole")]
    [ProducesResponseType(typeof(ExhibitionDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(HttpValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<ExhibitionDto>> UpdateExhibition(Guid id, [FromBody] UpdateExhibitionCommand command,
        CancellationToken cancellationToken = default)
    {
        if (id != command.Id)
        {
            return ProblemResults.BadRequest("The ID in the URL must match the ID in the request body.");
        }

        _logger.LogInformation("Updating exhibition with ID: {ExhibitionId}", id);

        var response = await _mediator.Send(command, cancellationToken);

        if (!response.Success)
        {
            return ProblemResults.From(response);
        }

        await InvalidatePaintingsCacheAsync();
        return Ok(response.Exhibition);
    }

    /// <summary>
    /// Delete an exhibition
    /// </summary>
    /// <param name="id">Exhibition ID to delete</param>
    /// <param name="cancellationToken">Cancels the request</param>
    /// <returns>Success message</returns>
    [HttpDelete("{id}")]
    [Authorize(Policy = "RequireAdminRole")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> DeleteExhibition(Guid id, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Deleting exhibition with ID: {ExhibitionId}", id);

        var response = await _mediator.Send(new DeleteExhibitionCommand { Id = id }, cancellationToken);

        if (!response.Success)
        {
            return ProblemResults.From(response);
        }

        await InvalidatePaintingsCacheAsync();
        return Ok(new { message = response.Message });
    }

    /// <summary>
    /// Add a painting to an exhibition
    /// </summary>
    /// <param name="exhibitionId">Exhibition ID</param>
    /// <param name="paintingId">Painting ID</param>
    /// <param name="cancellationToken">Cancels the request</param>
    /// <returns>Success message</returns>
    [HttpPost("{exhibitionId}/paintings/{paintingId}")]
    [Authorize(Policy = "RequireAdminRole")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> AddPaintingToExhibition(Guid exhibitionId, Guid paintingId,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Adding painting {PaintingId} to exhibition {ExhibitionId}", paintingId, exhibitionId);

        var response = await _mediator.Send(
            new AddPaintingToExhibitionCommand { ExhibitionId = exhibitionId, PaintingId = paintingId },
                cancellationToken);

        if (!response.Success)
        {
            return ProblemResults.From(response);
        }

        await InvalidatePaintingsCacheAsync();
        return Ok(new { message = response.Message });
    }

    /// <summary>
    /// Remove a painting from an exhibition
    /// </summary>
    /// <param name="exhibitionId">Exhibition ID</param>
    /// <param name="paintingId">Painting ID</param>
    /// <param name="cancellationToken">Cancels the request</param>
    /// <returns>Success message</returns>
    [HttpDelete("{exhibitionId}/paintings/{paintingId}")]
    [Authorize(Policy = "RequireAdminRole")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> RemovePaintingFromExhibition(Guid exhibitionId, Guid paintingId,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Removing painting {PaintingId} from exhibition {ExhibitionId}", paintingId,
            exhibitionId);

        var response = await _mediator.Send(
            new RemovePaintingFromExhibitionCommand { ExhibitionId = exhibitionId, PaintingId = paintingId },
                cancellationToken);

        if (!response.Success)
        {
            return ProblemResults.From(response);
        }

        await InvalidatePaintingsCacheAsync();
        return Ok(new { message = response.Message });
    }

    /// <summary>
    /// Cached paintings show artist names and exhibitions: drop them after a successful write here.
    /// </summary>
    private async Task InvalidatePaintingsCacheAsync()
    {
        // Not the request token: the write has already happened, so the cache must follow it.
        await _cache.RemoveByTagAsync(CacheTags.Paintings, CancellationToken.None);
    }

    private FileContentResult CalendarFile(CalendarFile file) =>
        File(Encoding.UTF8.GetBytes(file.Content), $"{CalendarContentType}; charset=utf-8", file.FileName);
}
