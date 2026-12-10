using ArtGallery.Application.DTOs;
using MediatR;

namespace ArtGallery.Application.Features.Paintings.Queries;

/// <summary>Returns the painting with its details, or <c>null</c> when it does not exist.</summary>
public class GetPaintingDetailQuery : IRequest<PaintingDetailDto?>
{
    public Guid Id { get; set; }
}
