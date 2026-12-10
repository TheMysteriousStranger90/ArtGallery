using ArtGallery.Application.Contracts;
using ArtGallery.Application.Contracts.Infrastructure;
using ArtGallery.Application.Specifications;
using ArtGallery.Domain.Entities;
using ArtGallery.Application.Responses;
using MediatR;

namespace ArtGallery.Application.Features.Paintings.Commands;

public class DeletePaintingCommandHandler : IRequestHandler<DeletePaintingCommand, DeletePaintingCommandResponse>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IImageService _imageService;

    public DeletePaintingCommandHandler(IUnitOfWork unitOfWork, IImageService imageService)
    {
        _unitOfWork = unitOfWork;
        _imageService = imageService;
    }

    public async Task<DeletePaintingCommandResponse> Handle(DeletePaintingCommand request,
        CancellationToken cancellationToken)
    {
        var response = new DeletePaintingCommandResponse();

        var painting = await _unitOfWork.PaintingRepository.GetByIdAsync(request.Id, cancellationToken);
        if (painting == null)
        {
            return response.NotFound($"Painting with ID {request.Id} not found.");
        }

        // Images are deleted from the image host only after the commit, so a rollback keeps them.
        List<string> imagePublicIds = [];

        await _unitOfWork.ExecuteWithTransactionAsync(async () =>
        {
            var paintingImages = await _unitOfWork.Repository<PaintingImage>()
                .ListAsync(new BaseSpecification<PaintingImage>(pi => pi.PaintingId == request.Id), cancellationToken);

            imagePublicIds = paintingImages
                .Select(image => image.PublicId)
                .Where(publicId => !string.IsNullOrEmpty(publicId))
                .ToList();

            await _unitOfWork.PaintingRepository.RemoveAsync(painting, cancellationToken);
            await _unitOfWork.CompleteAsync(cancellationToken);
        }, cancellationToken);

        foreach (var publicId in imagePublicIds)
        {
            await _imageService.DeleteImageAsync(publicId);
        }

        response.Message = $"Painting {painting.Title} was successfully deleted.";
        return response;
    }
}
