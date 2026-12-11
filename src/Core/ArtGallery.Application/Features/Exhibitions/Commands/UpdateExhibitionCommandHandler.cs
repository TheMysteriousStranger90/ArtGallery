using ArtGallery.Application.Contracts;
using ArtGallery.Application.DTOs;
using ArtGallery.Application.Responses;
using ArtGallery.Application.Specifications;
using ArtGallery.Domain.Entities;
using AutoMapper;
using MediatR;

namespace ArtGallery.Application.Features.Exhibitions.Commands;

public class
    UpdateExhibitionCommandHandler : IRequestHandler<UpdateExhibitionCommand, UpdateExhibitionCommandResponse>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;

    public UpdateExhibitionCommandHandler(IUnitOfWork unitOfWork, IMapper mapper)
    {
        _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
        _mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));
    }

    public async Task<UpdateExhibitionCommandResponse> Handle(UpdateExhibitionCommand request,
        CancellationToken cancellationToken)
    {
        var response = new UpdateExhibitionCommandResponse();

        var validationResult = await new UpdateExhibitionCommandValidator(_unitOfWork)
            .ValidateAsync(request, cancellationToken);
        if (!validationResult.IsValid)
        {
            return response.ValidationFailed(validationResult.Errors.Select(e => e.ErrorMessage));
        }

        var exhibition = await _unitOfWork.Repository<Exhibition>().GetByIdAsync(request.Id, cancellationToken);
        if (exhibition == null)
        {
            return response.NotFound($"Exhibition with ID {request.Id} not found.");
        }

        await _unitOfWork.ExecuteWithTransactionAsync(async () =>
        {
            exhibition.Title = request.Title!;
            exhibition.Description = request.Description!;
            exhibition.StartDate = request.StartDate;
            exhibition.EndDate = request.EndDate;
            exhibition.ExternalVenueAddress = request.ExternalVenueAddress;
            exhibition.MuseumId = request.MuseumId;

            await _unitOfWork.Repository<Exhibition>().UpdateAsync(exhibition, cancellationToken);

            var existingPaintings = await _unitOfWork.Repository<PaintingExhibition>()
                .ListAsync(new BaseSpecification<PaintingExhibition>(pe => pe.ExhibitionId == request.Id),
                    cancellationToken);

            foreach (var paintingExhibition in existingPaintings)
            {
                await _unitOfWork.Repository<PaintingExhibition>().RemoveAsync(paintingExhibition, cancellationToken);
            }

            if (request.PaintingIds?.Any() == true)
            {
                foreach (var paintingId in request.PaintingIds)
                {
                    var paintingExhibition = new PaintingExhibition
                    {
                        ExhibitionId = exhibition.Id,
                        PaintingId = paintingId
                    };

                    await _unitOfWork.Repository<PaintingExhibition>().AddAsync(paintingExhibition, cancellationToken);
                }
            }

            await _unitOfWork.CompleteAsync(cancellationToken);
        }, cancellationToken);

        var updatedExhibition = await _unitOfWork.ExhibitionRepository.GetExhibitionWithPaintingsAsync(request.Id,
            cancellationToken);
        response.Exhibition = _mapper.Map<ExhibitionDto>(updatedExhibition);
        response.Message = "Exhibition updated successfully.";
        return response;
    }
}
