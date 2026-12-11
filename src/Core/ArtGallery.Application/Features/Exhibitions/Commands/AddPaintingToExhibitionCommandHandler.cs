using ArtGallery.Application.Contracts;
using ArtGallery.Application.Responses;
using ArtGallery.Domain.Entities;
using MediatR;

namespace ArtGallery.Application.Features.Exhibitions.Commands;

public class
    AddPaintingToExhibitionCommandHandler : IRequestHandler<AddPaintingToExhibitionCommand,
    ManagePaintingCommandResponse>
{
    private readonly IUnitOfWork _unitOfWork;

    public AddPaintingToExhibitionCommandHandler(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
    }

    public async Task<ManagePaintingCommandResponse> Handle(AddPaintingToExhibitionCommand request,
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
        if (existingRelation != null)
        {
            response.Message = "Painting is already part of this exhibition.";
            return response;
        }

        var paintingExhibition = new PaintingExhibition
        {
            ExhibitionId = request.ExhibitionId,
            PaintingId = request.PaintingId
        };

        await _unitOfWork.Repository<PaintingExhibition>().AddAsync(paintingExhibition, cancellationToken);
        await _unitOfWork.CompleteAsync(cancellationToken);

        response.Message = "Painting successfully added to the exhibition.";
        return response;
    }
}
