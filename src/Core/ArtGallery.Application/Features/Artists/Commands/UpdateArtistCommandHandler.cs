using ArtGallery.Application.Contracts;
using ArtGallery.Application.Contracts.Infrastructure;
using ArtGallery.Application.DTOs;
using ArtGallery.Application.Responses;
using ArtGallery.Domain.Entities;
using AutoMapper;
using CloudinaryDotNet.Actions;
using MediatR;

namespace ArtGallery.Application.Features.Artists.Commands;

public class UpdateArtistCommandHandler : IRequestHandler<UpdateArtistCommand, UpdateArtistCommandResponse>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;
    private readonly IImageService _imageService;

    public UpdateArtistCommandHandler(
        IUnitOfWork unitOfWork,
        IMapper mapper,
        IImageService imageService)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
        _imageService = imageService;
    }

    public async Task<UpdateArtistCommandResponse> Handle(UpdateArtistCommand request,
        CancellationToken cancellationToken)
    {
        var response = new UpdateArtistCommandResponse();

        var validationResult = await new UpdateArtistCommandValidator().ValidateAsync(request, cancellationToken);
        if (!validationResult.IsValid)
        {
            return response.ValidationFailed(validationResult.Errors.Select(e => e.ErrorMessage));
        }

        var artistToUpdate = await _unitOfWork.ArtistRepository.GetArtistWithPaintingsForUpdateAsync(request.Id,
            cancellationToken);
        if (artistToUpdate == null)
        {
            return response.NotFound($"Artist with ID {request.Id} not found.");
        }

        var existingMainImage = await _unitOfWork.Repository<ArtistImage>()
            .GetByConditionAsync(ai => ai.ArtistId == request.Id && ai.IsMain, cancellationToken);

        ImageUploadResult? imageUploadResult = null;
        if (request.Image != null)
        {
            imageUploadResult = await _imageService.AddImageAsync(request.Image, ImageKind.Portrait);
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
                if (existingMainImage != null)
                {
                    replacedImagePublicId = existingMainImage.PublicId;
                    existingMainImage.PictureUrl = imageUploadResult.SecureUrl.ToString();
                    existingMainImage.PublicId = imageUploadResult.PublicId;
                    await _unitOfWork.Repository<ArtistImage>().UpdateAsync(existingMainImage, cancellationToken);
                }
                else
                {
                    var artistImage = new ArtistImage
                    {
                        ArtistId = artistToUpdate.Id,
                        PictureUrl = imageUploadResult.SecureUrl.ToString(),
                        PublicId = imageUploadResult.PublicId,
                        IsMain = true
                    };

                    await _unitOfWork.Repository<ArtistImage>().AddAsync(artistImage, cancellationToken);
                }
            }
            else if (!request.KeepExistingImage && existingMainImage != null)
            {
                replacedImagePublicId = existingMainImage.PublicId;
                _unitOfWork.ImageRepository.RemoveArtistImage(existingMainImage);
            }

            artistToUpdate.FirstName = request.FirstName!;
            artistToUpdate.LastName = request.LastName!;
            artistToUpdate.BirthDate = request.BirthDate?.DateTime;
            artistToUpdate.DeathDate = request.DeathDate?.DateTime;
            artistToUpdate.Nationality = request.Nationality ?? string.Empty;

            await _unitOfWork.ArtistRepository.UpdateAsync(artistToUpdate, cancellationToken);

            if (request.Biography != null)
            {
                var biography = await _unitOfWork.Repository<Biography>()
                    .GetByConditionAsync(b => b.ArtistId == request.Id, cancellationToken);

                if (biography == null)
                {
                    biography = new Biography
                    {
                        ArtistId = request.Id,
                        Content = request.Biography.Content!,
                        ShortDescription = request.Biography.ShortDescription!,
                        References = request.Biography.References ?? string.Empty
                    };

                    await _unitOfWork.Repository<Biography>().AddAsync(biography, cancellationToken);
                }
                else
                {
                    biography.Content = request.Biography.Content!;
                    biography.ShortDescription = request.Biography.ShortDescription!;
                    biography.References = request.Biography.References ?? string.Empty;

                    await _unitOfWork.Repository<Biography>().UpdateAsync(biography, cancellationToken);
                }
            }

            await _unitOfWork.CompleteAsync(cancellationToken);
        }, cancellationToken);

        if (!string.IsNullOrEmpty(replacedImagePublicId))
        {
            await _imageService.DeleteImageAsync(replacedImagePublicId);
        }

        var updatedArtist = await _unitOfWork.ArtistRepository.GetArtistWithPaintingsAsync(request.Id,
            cancellationToken);
        response.Artist = _mapper.Map<ArtistDto>(updatedArtist);
        return response;
    }
}
