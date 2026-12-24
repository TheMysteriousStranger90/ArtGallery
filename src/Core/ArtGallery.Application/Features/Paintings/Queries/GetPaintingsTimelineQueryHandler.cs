using ArtGallery.Application.Contracts;
using ArtGallery.Application.DTOs;
using MediatR;

namespace ArtGallery.Application.Features.Paintings.Queries;

public sealed class GetPaintingsTimelineQueryHandler(IUnitOfWork unitOfWork)
    : IRequestHandler<GetPaintingsTimelineQuery, IReadOnlyList<TimelinePaintingDto>>
{
    public Task<IReadOnlyList<TimelinePaintingDto>> Handle(GetPaintingsTimelineQuery request,
        CancellationToken cancellationToken) =>
        unitOfWork.PaintingRepository.GetTimelineAsync(cancellationToken);
}
