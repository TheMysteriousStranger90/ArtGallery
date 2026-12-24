using ArtGallery.Application.DTOs;
using ArtGallery.Application.Features.Tags.Commands;
using ArtGallery.Application.Features.Tags.Queries;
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
public class TagsController : ControllerBase
{
    private readonly HybridCache _cache;
    private readonly IMediator _mediator;
    private readonly ILogger<TagsController> _logger;

    public TagsController(IMediator mediator, ILogger<TagsController> logger, HybridCache cache)
    {
        _mediator = mediator;
        _logger = logger;
        _cache = cache;
    }

    /// <summary>Get all tags</summary>
    [HttpGet]
    [AllowAnonymous]
    [ProducesResponseType(typeof(List<TagDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<List<TagDto>>> GetTags(CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Getting all tags");
        var result = await _mediator.Send(new GetTagsListQuery(), cancellationToken);
        return Ok(result.Tags);
    }

    /// <summary>Get a specific tag by ID</summary>
    [HttpGet("{id}")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(TagDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TagDto>> GetTag(Guid id, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Getting tag with ID: {TagId}", id);
        var result = await _mediator.Send(new GetTagDetailQuery { Id = id }, cancellationToken);

        return result.Success ? Ok(result.Tag) : ProblemResults.From(result);
    }

    /// <summary>Create a new tag (Admin only)</summary>
    [HttpPost]
    [Authorize(Policy = "RequireAdminRole")]
    [ProducesResponseType(typeof(TagDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(HttpValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<TagDto>> CreateTag([FromBody] CreateTagCommand command,
        CancellationToken cancellationToken = default)
    {
        var result = await _mediator.Send(command, cancellationToken);

        return result.Success
            ? CreatedAtAction(nameof(GetTag), new { id = result.Tag!.Id }, result.Tag)
            : ProblemResults.From(result);
    }

    /// <summary>Update an existing tag (Admin only)</summary>
    [HttpPut("{id}")]
    [Authorize(Policy = "RequireAdminRole")]
    [ProducesResponseType(typeof(TagDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(HttpValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<TagDto>> UpdateTag(Guid id, [FromBody] UpdateTagCommand command,
        CancellationToken cancellationToken = default)
    {
        if (id != command.Id)
        {
            return ProblemResults.BadRequest("The ID in the URL must match the ID in the request body.");
        }

        _logger.LogInformation("Updating tag with ID: {TagId}", id);
        var result = await _mediator.Send(command, cancellationToken);

        if (!result.Success)
        {
            return ProblemResults.From(result);
        }

        // Paintings show the names of their tags.
        await _cache.RemoveByTagAsync(CacheTags.Paintings, cancellationToken);
        return Ok(result.Tag);
    }

    /// <summary>Delete a tag (Admin only)</summary>
    [HttpDelete("{id}")]
    [Authorize(Policy = "RequireAdminRole")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> DeleteTag(Guid id, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Deleting tag with ID: {TagId}", id);
        var result = await _mediator.Send(new DeleteTagCommand { Id = id }, cancellationToken);

        if (!result.Success)
        {
            return ProblemResults.From(result);
        }

        await _cache.RemoveByTagAsync(CacheTags.Paintings, cancellationToken);
        return Ok(new { message = result.Message });
    }
}
