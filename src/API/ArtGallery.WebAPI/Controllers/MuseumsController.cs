using ArtGallery.Application.DTOs;
using ArtGallery.Application.Features.Museums.Queries;
using ArtGallery.WebAPI.Errors;
using Asp.Versioning;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ArtGallery.WebAPI.Controllers;

[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
[ApiVersion("1.0")]
public class MuseumsController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly ILogger<MuseumsController> _logger;

    public MuseumsController(IMediator mediator, ILogger<MuseumsController> logger)
    {
        _mediator = mediator;
        _logger = logger;
    }

    /// <summary>
    /// Get all museums
    /// </summary>
    [HttpGet]
    [AllowAnonymous]
    [ProducesResponseType(typeof(List<MuseumBriefDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<List<MuseumBriefDto>>> GetMuseums(CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Getting all museums");
        var result = await _mediator.Send(new GetMuseumsListQuery(), cancellationToken);
        return Ok(result);
    }

    /// <summary>
    /// Get museum by ID with its paintings
    /// </summary>
    [HttpGet("{id:guid}")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(MuseumDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<MuseumDetailDto>> GetMuseum(Guid id, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Getting museum with ID: {Id}", id);
        var result = await _mediator.Send(new GetMuseumDetailQuery { Id = id }, cancellationToken);

        return result is null ? ProblemResults.NotFound($"Museum with ID {id} not found.") : Ok(result);
    }
}
