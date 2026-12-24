using ArtGallery.Application.Contracts;
using ArtGallery.Application.Contracts.Infrastructure;
using ArtGallery.Application.DTOs;
using ArtGallery.Application.Responses;
using ArtGallery.Domain.Entities;
using AutoMapper;
using CloudinaryDotNet.Actions;
using MediatR;

namespace ArtGallery.Application.Features.Paintings.Commands;

public class CreatePaintingCommandHandler : IRequestHandler<CreatePaintingCommand, CreatePaintingCommandResponse>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;
    private readonly IImageService _imageService;
    private readonly TimeProvider _timeProvider;

    public CreatePaintingCommandHandler(
        IUnitOfWork unitOfWork,
        IMapper mapper,
        IImageService imageService,
        TimeProvider timeProvider)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
        _imageService = imageService;
        _timeProvider = timeProvider;
    }

    public async Task<CreatePaintingCommandResponse> Handle(CreatePaintingCommand request,
        CancellationToken cancellationToken)
    {
        var response = new CreatePaintingCommandResponse();

        var validationResult = await new CreatePaintingCommandValidator(_unitOfWork, _timeProvider)
            .ValidateAsync(request, cancellationToken);
        if (!validationResult.IsValid)
        {
            return response.ValidationFailed(validationResult.Errors.Select(e => e.ErrorMessage));
        }

        // Upload before the transaction: a rejected image is the caller's problem, not a database failure.
        ImageUploadResult? uploadedImage = null;
        if (request.Image != null)
        {
            uploadedImage = await _imageService.AddImageAsync(request.Image, ImageKind.Painting);
            if (uploadedImage.Error != null)
            {
                return response.BadRequest(ErrorCodes.ImageUploadFailed,
                    $"Image upload failed: {uploadedImage.Error.Message}");
            }
        }

        Painting? createdPainting = null;

        await _unitOfWork.ExecuteWithTransactionAsync(async () =>
        {
            var painting = new Painting
            {
                Title = request.Title!,
                Description = request.Description!,
                CreationYear = request.CreationYear,
                Medium = request.Medium!,
                Dimensions = request.Dimensions ?? string.Empty,
                PaintType = request.PaintType,
                ArtistId = request.ArtistId,
                GenreId = request.GenreId,
                MuseumId = request.MuseumId
            };

            if (uploadedImage != null)
            {
                painting.ImageUrl = uploadedImage.SecureUrl.ToString();
            }

            await _unitOfWork.PaintingRepository.AddAsync(painting, cancellationToken);
            await _unitOfWork.CompleteAsync(cancellationToken);

            if (uploadedImage != null)
            {
                var paintingImage = new PaintingImage
                {
                    PictureUrl = uploadedImage.SecureUrl.ToString(),
                    PublicId = uploadedImage.PublicId,
                    IsMain = true,
                    PaintingId = painting.Id
                };

                await _unitOfWork.Repository<PaintingImage>().AddAsync(paintingImage, cancellationToken);
            }

            if (request.TagIds?.Any() == true)
            {
                foreach (var tagId in request.TagIds.Distinct())
                {
                    var paintingTag = new PaintingTag { PaintingId = painting.Id, TagId = tagId };
                    await _unitOfWork.Repository<PaintingTag>().AddAsync(paintingTag, cancellationToken);
                }
            }

            await _unitOfWork.CompleteAsync(cancellationToken);

            createdPainting = painting;
        }, cancellationToken);

        var paintingWithDetails = await _unitOfWork.PaintingRepository.GetPaintingWithDetailsAsync(createdPainting!.Id,
            cancellationToken);
        response.Painting = _mapper.Map<PaintingDto>(paintingWithDetails);
        return response;
    }
}
