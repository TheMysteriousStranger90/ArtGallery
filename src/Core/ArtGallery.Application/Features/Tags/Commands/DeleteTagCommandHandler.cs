using ArtGallery.Application.Contracts;
using ArtGallery.Application.Responses;
using MediatR;

namespace ArtGallery.Application.Features.Tags.Commands;

public class DeleteTagCommandHandler : IRequestHandler<DeleteTagCommand, DeleteTagCommandResponse>
{
    private readonly IUnitOfWork _unitOfWork;

    public DeleteTagCommandHandler(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<DeleteTagCommandResponse> Handle(DeleteTagCommand request, CancellationToken cancellationToken)
    {
        var response = new DeleteTagCommandResponse();

        var tag = await _unitOfWork.TagRepository.GetByIdAsync(request.Id, cancellationToken);
        if (tag == null)
        {
            return response.NotFound($"Tag with ID {request.Id} not found.");
        }

        await _unitOfWork.TagRepository.RemoveAsync(tag, cancellationToken);
        response.Message = $"Tag '{tag.Name}' was successfully deleted";
        return response;
    }
}
