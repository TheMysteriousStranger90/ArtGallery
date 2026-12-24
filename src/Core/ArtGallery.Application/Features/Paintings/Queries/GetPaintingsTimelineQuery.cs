using ArtGallery.Application.DTOs;
using MediatR;

namespace ArtGallery.Application.Features.Paintings.Queries;

/// <summary>Returns every painting from the oldest to the newest.</summary>
public sealed record GetPaintingsTimelineQuery : IRequest<IReadOnlyList<TimelinePaintingDto>>;
