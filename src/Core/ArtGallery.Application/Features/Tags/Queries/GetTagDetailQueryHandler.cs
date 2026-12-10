using ArtGallery.Application.Contracts;
using ArtGallery.Application.DTOs;
using AutoMapper;
using ArtGallery.Application.Responses;
using MediatR;

namespace ArtGallery.Application.Features.Tags.Queries;

public class GetTagDetailQueryHandler : IRequestHandler<GetTagDetailQuery, TagDetailResponse>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;

    public GetTagDetailQueryHandler(IUnitOfWork unitOfWork, IMapper mapper)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
    }

    public async Task<TagDetailResponse> Handle(GetTagDetailQuery request, CancellationToken cancellationToken)
    {
        var response = new TagDetailResponse();

        var tag = await _unitOfWork.TagRepository.GetByIdAsync(request.Id, cancellationToken);
        if (tag == null)
        {
            return response.NotFound($"Tag with ID {request.Id} not found.");
        }

        response.Tag = _mapper.Map<TagDto>(tag);
        return response;
    }
}
