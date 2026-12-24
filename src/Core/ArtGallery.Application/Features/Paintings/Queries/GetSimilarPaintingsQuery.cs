using ArtGallery.Application.DTOs;
using MediatR;

namespace ArtGallery.Application.Features.Paintings.Queries;

/// <summary>
/// Returns up to six other paintings, by the same artist first and then of the same genre,
/// or <c>null</c> when the painting does not exist.
/// </summary>
public sealed record GetSimilarPaintingsQuery(Guid PaintingId) : IRequest<List<PaintingDto>?>;
