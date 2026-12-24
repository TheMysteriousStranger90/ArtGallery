using ArtGallery.Application.Contracts;
using ArtGallery.Application.Contracts.Infrastructure;
using ArtGallery.Application.DTOs;
using ArtGallery.Application.Responses;
using ArtGallery.Domain.Entities;
using AutoMapper;
using CloudinaryDotNet.Actions;
using MediatR;

namespace ArtGallery.Application.Features.Paintings.Commands;

public class UpdatePaintingCommandHandler : IRequestHandler<UpdatePaintingCommand, UpdatePaintingCommandResponse>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;
    private readonly IImageService _imageService;
    private readonly TimeProvider _timeProvider;

    public UpdatePaintingCommandHandler(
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

    public async Task<UpdatePaintingCommandResponse> Handle(UpdatePaintingCommand request,
        CancellationToken cancellationToken)
    {
        var response = new UpdatePaintingCommandResponse();

        var validationResult = await new UpdatePaintingCommandValidator(_unitOfWork, _timeProvider)
            .ValidateAsync(request, cancellationToken);
        if (!validationResult.IsValid)
        {
            return response.ValidationFailed(validationResult.Errors.Select(e => e.ErrorMessage));
        }

        var painting = await _unitOfWork.PaintingRepository.GetPaintingWithDetailsForUpdateAsync(request.Id,
            cancellationToken);
        if (painting == null)
        {
            return response.NotFound($"Painting with ID {request.Id} not found.");
        }

        var existingMainImage = painting.PaintingImages.FirstOrDefault(pi => pi.IsMain);

        ImageUploadResult? imageUploadResult = null;
        if (request.Image != null)
        {
            imageUploadResult = await _imageService.AddImageAsync(request.Image, ImageKind.Painting);
            if (imageUploadResult.Error != null)
            {
                return response.BadRequest(ErrorCodes.ImageUploadFailed,
                    $"Image upload failed: {imageUploadResult.Error.Message}");
            }
        }

        // The replaced image is deleted from the image host only after the commit: deleting it inside the
        // transaction would lose the image whenever the transaction rolled back.
        string? replacedImagePublicId = null;

        await _unitOfWork.ExecuteWithTransactionAsync(async () =>
        {
            if (imageUploadResult != null)
            {
                painting.ImageUrl = imageUploadResult.SecureUrl.ToString();

                if (existingMainImage != null)
                {
                    replacedImagePublicId = existingMainImage.PublicId;
                    existingMainImage.PictureUrl = imageUploadResult.SecureUrl.ToString();
                    existingMainImage.PublicId = imageUploadResult.PublicId;
                }
                else
                {
                    var paintingImage = new PaintingImage
                    {
                        PictureUrl = imageUploadResult.SecureUrl.ToString(),
                        PublicId = imageUploadResult.PublicId,
                        IsMain = true,
                        PaintingId = painting.Id
                    };

                    await _unitOfWork.Repository<PaintingImage>().AddAsync(paintingImage, cancellationToken);
                }
            }
            else if (!request.KeepExistingImage && existingMainImage != null)
            {
                replacedImagePublicId = existingMainImage.PublicId;
                _unitOfWork.ImageRepository.RemovePaintingImage(existingMainImage);
                painting.ImageUrl = string.Empty;
            }

            painting.Title = request.Title!;
            painting.Description = request.Description!;
            painting.CreationYear = request.CreationYear;
            painting.Medium = request.Medium!;
            painting.Dimensions = request.Dimensions ?? string.Empty;
            painting.PaintType = request.PaintType;
            painting.ArtistId = request.ArtistId;
            painting.GenreId = request.GenreId;
            painting.MuseumId = request.MuseumId;

            foreach (var tag in painting.Tags.ToList())
            {
                await _unitOfWork.Repository<PaintingTag>().RemoveAsync(tag, cancellationToken);
            }

            foreach (var tagId in request.TagIds.Distinct())
            {
                var paintingTag = new PaintingTag { PaintingId = painting.Id, TagId = tagId };
                await _unitOfWork.Repository<PaintingTag>().AddAsync(paintingTag, cancellationToken);
            }

            await _unitOfWork.CompleteAsync(cancellationToken);
        }, cancellationToken);

        if (!string.IsNullOrEmpty(replacedImagePublicId))
        {
            await _imageService.DeleteImageAsync(replacedImagePublicId);
        }

        var updatedPainting = await _unitOfWork.PaintingRepository.GetPaintingWithDetailsAsync(request.Id,
            cancellationToken);
        response.Painting = _mapper.Map<PaintingDto>(updatedPainting);
        return response;
    }
}
