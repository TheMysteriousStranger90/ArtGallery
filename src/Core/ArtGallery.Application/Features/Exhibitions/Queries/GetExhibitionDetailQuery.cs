using ArtGallery.Application.DTOs;
using MediatR;

namespace ArtGallery.Application.Features.Exhibitions.Queries;

/// <summary>Returns the exhibition with its paintings, or <c>null</c> when it does not exist.</summary>
public class GetExhibitionDetailQuery : IRequest<ExhibitionDetailDto?>
{
    public Guid Id { get; set; }
}
