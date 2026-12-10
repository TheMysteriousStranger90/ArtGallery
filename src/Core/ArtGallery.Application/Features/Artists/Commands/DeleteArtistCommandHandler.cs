using ArtGallery.Application.Contracts;
using ArtGallery.Application.Contracts.Infrastructure;
using ArtGallery.Application.Specifications;
using ArtGallery.Domain.Entities;
using ArtGallery.Application.Responses;
using MediatR;

namespace ArtGallery.Application.Features.Artists.Commands;

public class DeleteArtistCommandHandler : IRequestHandler<DeleteArtistCommand, DeleteArtistCommandResponse>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IImageService _imageService;

    public DeleteArtistCommandHandler(IUnitOfWork unitOfWork, IImageService imageService)
    {
        _unitOfWork = unitOfWork;
        _imageService = imageService;
    }

    public async Task<DeleteArtistCommandResponse> Handle(DeleteArtistCommand request,
        CancellationToken cancellationToken)
    {
        var response = new DeleteArtistCommandResponse();

        var artist = await _unitOfWork.ArtistRepository.GetByIdAsync(request.Id, cancellationToken);
        if (artist == null)
        {
            return response.NotFound($"Artist with ID {request.Id} not found.");
        }

        // Images are deleted from the image host only after the commit, so a rollback keeps them.
        List<string> imagePublicIds = [];

        await _unitOfWork.ExecuteWithTransactionAsync(async () =>
        {
            var artistImages = await _unitOfWork.Repository<ArtistImage>()
                .ListAsync(new BaseSpecification<ArtistImage>(ai => ai.ArtistId == request.Id), cancellationToken);

            imagePublicIds = artistImages
                .Select(image => image.PublicId)
                .Where(publicId => !string.IsNullOrEmpty(publicId))
                .ToList();

            await _unitOfWork.ArtistRepository.RemoveAsync(artist, cancellationToken);
            await _unitOfWork.CompleteAsync(cancellationToken);
        }, cancellationToken);

        foreach (var publicId in imagePublicIds)
        {
            await _imageService.DeleteImageAsync(publicId);
        }

        response.Message = $"Artist {artist.FirstName} {artist.LastName} was successfully deleted.";
        return response;
    }
}
