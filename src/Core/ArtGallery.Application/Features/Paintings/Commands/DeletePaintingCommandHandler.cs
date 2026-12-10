using ArtGallery.Application.Contracts;
using ArtGallery.Application.Responses;
using MediatR;

namespace ArtGallery.Application.Features.Paintings.Commands;

/// <summary>
/// Soft-deletes the painting. Its images stay on the image host, so the painting can be restored.
/// </summary>
public class DeletePaintingCommandHandler : IRequestHandler<DeletePaintingCommand, DeletePaintingCommandResponse>
{
    private readonly IUnitOfWork _unitOfWork;

    public DeletePaintingCommandHandler(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<DeletePaintingCommandResponse> Handle(DeletePaintingCommand request,
        CancellationToken cancellationToken)
    {
        var response = new DeletePaintingCommandResponse();

        var painting = await _unitOfWork.PaintingRepository.GetByIdAsync(request.Id, cancellationToken);
        if (painting == null)
        {
            return response.NotFound($"Painting with ID {request.Id} not found.");
        }

        await _unitOfWork.PaintingRepository.RemoveAsync(painting, cancellationToken);

        response.Message = $"Painting {painting.Title} was successfully deleted.";
        return response;
    }
}
