using ArtGallery.Application.Contracts;
using ArtGallery.Application.DTOs;
using ArtGallery.Domain.Entities;
using AutoMapper;
using ArtGallery.Application.Responses;
using MediatR;

namespace ArtGallery.Application.Features.Tags.Commands;

public class CreateTagCommandHandler : IRequestHandler<CreateTagCommand, CreateTagCommandResponse>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;

    public CreateTagCommandHandler(IUnitOfWork unitOfWork, IMapper mapper)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
    }

    public async Task<CreateTagCommandResponse> Handle(CreateTagCommand request, CancellationToken cancellationToken)
    {
        var response = new CreateTagCommandResponse();

        var validationResult = await new CreateTagCommandValidator().ValidateAsync(request, cancellationToken);
        if (!validationResult.IsValid)
        {
            return response.ValidationFailed(validationResult.Errors.Select(e => e.ErrorMessage));
        }

        var name = request.Name.Trim();
        if (await _unitOfWork.TagRepository.GetTagByNameAsync(name, cancellationToken) != null)
        {
            return response.Conflict(ErrorCodes.TagNameTaken, $"A tag with the name '{name}' already exists.");
        }

        var tag = new Tag { Name = name };
        await _unitOfWork.TagRepository.AddAsync(tag, cancellationToken);

        response.Tag = _mapper.Map<TagDto>(tag);
        response.Message = "Tag created successfully";
        return response;
    }
}
