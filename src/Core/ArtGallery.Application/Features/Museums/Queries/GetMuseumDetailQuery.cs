using ArtGallery.Application.DTOs;
using MediatR;

namespace ArtGallery.Application.Features.Museums.Queries;

/// <summary>Returns the museum with its paintings, or <c>null</c> when it does not exist.</summary>
public class GetMuseumDetailQuery : IRequest<MuseumDetailDto?>
{
    public Guid Id { get; set; }
}
