using ArtGallery.Application.Contracts;
using ArtGallery.Application.DTOs;
using AutoMapper;
using MediatR;

namespace ArtGallery.Application.Features.Paintings.Queries;

public sealed class GetSimilarPaintingsQueryHandler(IUnitOfWork unitOfWork, IMapper mapper)
    : IRequestHandler<GetSimilarPaintingsQuery, List<PaintingDto>?>
{
    private const int MaxPaintings = 6;

    public async Task<List<PaintingDto>?> Handle(GetSimilarPaintingsQuery request, CancellationToken cancellationToken)
    {
        var paintings = await unitOfWork.PaintingRepository.GetSimilarPaintingsAsync(request.PaintingId, MaxPaintings,
            cancellationToken);

        return paintings is null ? null : mapper.Map<List<PaintingDto>>(paintings);
    }
}
