using ArtGallery.Application.Contracts;
using ArtGallery.Application.Contracts.Infrastructure;
using ArtGallery.Application.DTOs;
using ArtGallery.Application.Responses;
using ArtGallery.Domain.Entities;
using AutoMapper;
using CloudinaryDotNet.Actions;
using MediatR;

namespace ArtGallery.Application.Features.Artists.Commands;

public class CreateArtistCommandHandler : IRequestHandler<CreateArtistCommand, CreateArtistCommandResponse>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;
    private readonly IImageService _imageService;

    public CreateArtistCommandHandler(
        IUnitOfWork unitOfWork,
        IMapper mapper,
        IImageService imageService)
    {
        _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
        _mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));
        _imageService = imageService ?? throw new ArgumentNullException(nameof(imageService));
    }

    public async Task<CreateArtistCommandResponse> Handle(CreateArtistCommand request,
        CancellationToken cancellationToken)
    {
        var response = new CreateArtistCommandResponse();

        var validationResult = await new CreateArtistCommandValidator().ValidateAsync(request, cancellationToken);
        if (!validationResult.IsValid)
        {
            return response.ValidationFailed(validationResult.Errors.Select(e => e.ErrorMessage));
        }

        // Upload before the transaction: a rejected image is the caller's problem, not a database failure.
        ImageUploadResult? uploadedImage = null;
        if (request.Image != null)
        {
            uploadedImage = await _imageService.AddImageAsync(request.Image, ImageKind.Portrait);
            if (uploadedImage.Error != null)
            {
                return response.BadRequest(ErrorCodes.ImageUploadFailed,
                    $"Image upload failed: {uploadedImage.Error.Message}");
            }
        }

        Artist? createdArtist = null;

        await _unitOfWork.ExecuteWithTransactionAsync(async () =>
        {
            var artist = new Artist
            {
                FirstName = request.FirstName!,
                LastName = request.LastName!,
                BirthDate = request.BirthDate?.DateTime,
                DeathDate = request.DeathDate?.DateTime,
                Nationality = request.Nationality ?? string.Empty
            };

            await _unitOfWork.ArtistRepository.AddAsync(artist, cancellationToken);

            if (request.Biography != null)
            {
                var biography = new Biography
                {
                    ArtistId = artist.Id,
                    Content = request.Biography.Content!,
                    ShortDescription = request.Biography.ShortDescription!,
                    References = request.Biography.References ?? string.Empty
                };

                await _unitOfWork.Repository<Biography>().AddAsync(biography, cancellationToken);
            }

            if (uploadedImage != null)
            {
                var artistImage = new ArtistImage
                {
                    ArtistId = artist.Id,
                    PictureUrl = uploadedImage.SecureUrl.ToString(),
                    PublicId = uploadedImage.PublicId,
                    IsMain = true
                };

                await _unitOfWork.Repository<ArtistImage>().AddAsync(artistImage, cancellationToken);
            }

            await _unitOfWork.CompleteAsync(cancellationToken);

            createdArtist = artist;
        }, cancellationToken);

        var artistWithDetails = await _unitOfWork.ArtistRepository.GetArtistWithPaintingsAsync(createdArtist!.Id,
            cancellationToken);
        response.Artist = _mapper.Map<CreateArtistDto>(artistWithDetails);
        return response;
    }
}
