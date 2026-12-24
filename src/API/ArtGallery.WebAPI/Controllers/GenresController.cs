using ArtGallery.Application.DTOs;
using ArtGallery.Application.Features.Genres.Queries;
using Asp.Versioning;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ArtGallery.WebAPI.Controllers;

[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
[ApiVersion("1.0")]
public sealed class GenresController(IMediator mediator) : ControllerBase
{
    /// <summary>
    /// Get all genres, ordered by name
    /// </summary>
    [HttpGet]
    [AllowAnonymous]
    [ProducesResponseType(typeof(List<GenreDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<List<GenreDto>>> GetGenres(CancellationToken cancellationToken = default) =>
        Ok(await mediator.Send(new GetGenresListQuery(), cancellationToken));
}
