using ArtGallery.Application.Contracts;
using ArtGallery.Application.DTOs;
using ArtGallery.Application.Responses;
using ArtGallery.Domain.Entities;
using AutoMapper;
using MediatR;
using Microsoft.Extensions.Logging;

namespace ArtGallery.Application.Features.Exhibitions.Commands;

public class
    CreateExhibitionCommandHandler : IRequestHandler<CreateExhibitionCommand, CreateExhibitionCommandResponse>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;

    public CreateExhibitionCommandHandler(
        IUnitOfWork unitOfWork,
        IMapper mapper,
        ILogger<CreateExhibitionCommandHandler> logger)
    {
        _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
        _mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));
    }

    public async Task<CreateExhibitionCommandResponse> Handle(CreateExhibitionCommand request,
        CancellationToken cancellationToken)
    {
        var response = new CreateExhibitionCommandResponse();

        var validationResult = await new CreateExhibitionCommandValidator(_unitOfWork)
            .ValidateAsync(request, cancellationToken);
        if (!validationResult.IsValid)
        {
            return response.ValidationFailed(validationResult.Errors.Select(e => e.ErrorMessage));
        }

        Exhibition? createdExhibition = null;

        await _unitOfWork.ExecuteWithTransactionAsync(async () =>
        {
            var exhibition = new Exhibition
            {
                Title = request.Title!,
                Description = request.Description!,
                StartDate = request.StartDate,
                EndDate = request.EndDate,
                ExternalVenueAddress = request.ExternalVenueAddress,
                MuseumId = request.MuseumId
            };

            await _unitOfWork.Repository<Exhibition>().AddAsync(exhibition, cancellationToken);
            await _unitOfWork.CompleteAsync(cancellationToken);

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

                await _unitOfWork.CompleteAsync(cancellationToken);
            }

            createdExhibition = exhibition;
        }, cancellationToken);

        var exhibitionWithDetails = await _unitOfWork.ExhibitionRepository
            .GetExhibitionWithPaintingsAsync(createdExhibition!.Id, cancellationToken);
        response.Exhibition = _mapper.Map<ExhibitionDto>(exhibitionWithDetails);
        return response;
    }
}
