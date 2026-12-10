using ArtGallery.Application.Contracts;
using ArtGallery.Application.DTOs;
using AutoMapper;
using ArtGallery.Application.Responses;
using MediatR;

namespace ArtGallery.Application.Features.Tags.Commands;

public class UpdateTagCommandHandler : IRequestHandler<UpdateTagCommand, UpdateTagCommandResponse>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;

    public UpdateTagCommandHandler(IUnitOfWork unitOfWork, IMapper mapper)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
    }

    public async Task<UpdateTagCommandResponse> Handle(UpdateTagCommand request, CancellationToken cancellationToken)
    {
        var response = new UpdateTagCommandResponse();

        var validationResult = await new UpdateTagCommandValidator().ValidateAsync(request, cancellationToken);
        if (!validationResult.IsValid)
        {
            return response.ValidationFailed(validationResult.Errors.Select(e => e.ErrorMessage));
        }

        var tag = await _unitOfWork.TagRepository.GetByIdAsync(request.Id, cancellationToken);
        if (tag == null)
        {
            return response.NotFound($"Tag with ID {request.Id} not found.");
        }

        var name = request.Name.Trim();
        var existing = await _unitOfWork.TagRepository.GetTagByNameAsync(name, cancellationToken);
        if (existing != null && existing.Id != request.Id)
        {
            return response.Conflict(ErrorCodes.TagNameTaken, $"A tag with the name '{name}' already exists.");
        }

        tag.Name = name;
        await _unitOfWork.TagRepository.UpdateAsync(tag, cancellationToken);

        response.Tag = _mapper.Map<TagDto>(tag);
        response.Message = "Tag updated successfully";
        return response;
    }
}
