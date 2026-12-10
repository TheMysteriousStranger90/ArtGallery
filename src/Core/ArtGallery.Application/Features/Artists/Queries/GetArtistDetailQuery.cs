using ArtGallery.Application.DTOs;
using MediatR;

namespace ArtGallery.Application.Features.Artists.Queries;

/// <summary>Returns the artist with paintings, or <c>null</c> when it does not exist.</summary>
public class GetArtistDetailQuery : IRequest<ArtistDetailDto?>
{
    public Guid Id { get; set; }
}
