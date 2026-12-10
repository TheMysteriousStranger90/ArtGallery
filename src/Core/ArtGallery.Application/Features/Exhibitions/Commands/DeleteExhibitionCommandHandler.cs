using ArtGallery.Application.Contracts;
using ArtGallery.Domain.Entities;
using ArtGallery.Application.Responses;
using MediatR;

namespace ArtGallery.Application.Features.Exhibitions.Commands;

public class DeleteExhibitionCommandHandler : IRequestHandler<DeleteExhibitionCommand, DeleteExhibitionCommandResponse>
{
    private readonly IUnitOfWork _unitOfWork;

    public DeleteExhibitionCommandHandler(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<DeleteExhibitionCommandResponse> Handle(DeleteExhibitionCommand request,
        CancellationToken cancellationToken)
    {
        var response = new DeleteExhibitionCommandResponse();

        var exhibition = await _unitOfWork.Repository<Exhibition>().GetByIdAsync(request.Id, cancellationToken);
        if (exhibition == null)
        {
            return response.NotFound($"Exhibition with ID {request.Id} not found.");
        }

        await _unitOfWork.ExecuteWithTransactionAsync(async () =>
        {
            await _unitOfWork.Repository<Exhibition>().RemoveAsync(exhibition, cancellationToken);
            await _unitOfWork.CompleteAsync(cancellationToken);
        }, cancellationToken);

        response.Message = $"Exhibition '{exhibition.Title}' was successfully deleted.";
        return response;
    }
}
