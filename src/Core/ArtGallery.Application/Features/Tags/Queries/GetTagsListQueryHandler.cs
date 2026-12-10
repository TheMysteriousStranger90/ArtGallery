using ArtGallery.Application.Contracts;
using ArtGallery.Application.DTOs;
using AutoMapper;
using MediatR;

namespace ArtGallery.Application.Features.Tags.Queries;

public class GetTagsListQueryHandler : IRequestHandler<GetTagsListQuery, TagsListResponse>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;

    public GetTagsListQueryHandler(IUnitOfWork unitOfWork, IMapper mapper)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
    }

    public async Task<TagsListResponse> Handle(GetTagsListQuery request, CancellationToken cancellationToken)
    {
        var tags = await _unitOfWork.TagRepository.GetAllTagsAsync(cancellationToken);
        var tagDtos = _mapper.Map<List<TagDto>>(tags);

        return new TagsListResponse { Tags = tagDtos, Count = tagDtos.Count };
    }
}
