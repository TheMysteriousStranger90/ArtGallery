using ArtGallery.Application.Contracts;
using ArtGallery.Domain.Entities;
using ArtGallery.Application.Responses;
using MediatR;

namespace ArtGallery.Application.Features.Exhibitions.Commands;

public class
    RemovePaintingFromExhibitionCommandHandler : IRequestHandler<RemovePaintingFromExhibitionCommand,
    ManagePaintingCommandResponse>
{
    private readonly IUnitOfWork _unitOfWork;

    public RemovePaintingFromExhibitionCommandHandler(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
    }

    public async Task<ManagePaintingCommandResponse> Handle(RemovePaintingFromExhibitionCommand request,
        CancellationToken cancellationToken)
    {
        var response = new ManagePaintingCommandResponse();

        var exhibition = await _unitOfWork.Repository<Exhibition>().GetByIdAsync(request.ExhibitionId,
            cancellationToken);
        if (exhibition == null)
        {
            return response.NotFound($"Exhibition with ID {request.ExhibitionId} not found.");
        }

        var painting = await _unitOfWork.Repository<Painting>().GetByIdAsync(request.PaintingId, cancellationToken);
        if (painting == null)
        {
            return response.NotFound($"Painting with ID {request.PaintingId} not found.");
        }

        var existingRelation = await _unitOfWork.Repository<PaintingExhibition>()
            .GetByConditionAsync(pe => pe.ExhibitionId == request.ExhibitionId && pe.PaintingId == request.PaintingId,
                cancellationToken);
        if (existingRelation == null)
        {
            return response.NotFound(
                $"Painting with ID {request.PaintingId} is not part of exhibition with ID {request.ExhibitionId}.",
                ErrorCodes.PaintingNotInExhibition);
        }

        await _unitOfWork.ExecuteWithTransactionAsync(async () =>
        {
            await _unitOfWork.Repository<PaintingExhibition>().RemoveAsync(existingRelation, cancellationToken);
            await _unitOfWork.CompleteAsync(cancellationToken);
        }, cancellationToken);

        response.Message = $"Painting '{painting.Title}' was successfully removed from exhibition '{exhibition.Title}'.";
        return response;
    }
}
