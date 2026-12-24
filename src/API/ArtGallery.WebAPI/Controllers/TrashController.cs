using ArtGallery.Application.DTOs;
using ArtGallery.Application.Features.Trash.Commands;
using ArtGallery.Application.Features.Trash.Queries;
using ArtGallery.Application.Helpers;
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
public sealed class TrashController(IMediator mediator, HybridCache cache, ILogger<TrashController> logger)
    : ControllerBase
{
    /// <summary>
    /// Get the deleted records of one type, the last deleted first (Admin only)
    /// </summary>
    [HttpGet]
    [Authorize(Policy = "RequireAdminRole")]
    [ProducesResponseType(typeof(Pagination<TrashItemDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(HttpValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<Pagination<TrashItemDto>>> GetTrash([FromQuery] TrashType type,
        [FromQuery] int pageIndex = 1, [FromQuery] int pageSize = 20, CancellationToken cancellationToken = default) =>
        Ok(await mediator.Send(new GetTrashQuery(type, pageIndex, pageSize), cancellationToken));

    /// <summary>
    /// Restore a deleted record; an artist returns with the paintings deleted together with them (Admin only)
    /// </summary>
    [HttpPost("{type}/{id:guid}/restore")]
    [Authorize(Policy = "RequireAdminRole")]
    [ProducesResponseType(typeof(RestoredItemDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(HttpValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<RestoredItemDto>> Restore(TrashType type, Guid id,
        CancellationToken cancellationToken = default)
    {
        logger.LogInformation("Restoring {TrashType} {Id} from the trash", type, id);

        var response = await mediator.Send(new RestoreTrashItemCommand(type, id), cancellationToken);
        if (!response.Success)
        {
            return ProblemResults.From(response);
        }

        // The record is restored: a cancelled request must not leave the old lists in the cache.
        await cache.RemoveByTagAsync(CacheTags.Paintings, CancellationToken.None);
        return Ok(response.Item);
    }
}
