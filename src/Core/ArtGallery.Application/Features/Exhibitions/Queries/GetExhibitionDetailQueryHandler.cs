using ArtGallery.Application.Contracts;
using ArtGallery.Application.DTOs;
using AutoMapper;
using MediatR;

namespace ArtGallery.Application.Features.Exhibitions.Queries;

public class GetExhibitionDetailQueryHandler : IRequestHandler<GetExhibitionDetailQuery, ExhibitionDetailDto?>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;

    public GetExhibitionDetailQueryHandler(IUnitOfWork unitOfWork, IMapper mapper)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
    }

    public async Task<ExhibitionDetailDto?> Handle(GetExhibitionDetailQuery request,
        CancellationToken cancellationToken)
    {
        var exhibition = await _unitOfWork.ExhibitionRepository.GetExhibitionWithPaintingsAsync(request.Id,
            cancellationToken);

        return exhibition == null ? null : _mapper.Map<ExhibitionDetailDto>(exhibition);
    }
}
