using ArtGallery.Application.Contracts;
using ArtGallery.Application.Responses;
using MediatR;

namespace ArtGallery.Application.Features.Paintings.Commands;

public class
    AddPaintingToFavoriteCommandHandler : IRequestHandler<AddPaintingToFavoriteCommand,
    AddPaintingToFavoriteCommandResponse>
{
    private readonly IUnitOfWork _unitOfWork;

    public AddPaintingToFavoriteCommandHandler(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<AddPaintingToFavoriteCommandResponse> Handle(
        AddPaintingToFavoriteCommand request, CancellationToken cancellationToken)
    {
        var response = new AddPaintingToFavoriteCommandResponse();

        var painting = await _unitOfWork.PaintingRepository.GetByIdAsync(request.PaintingId, cancellationToken);
        if (painting == null)
        {
            return response.NotFound($"Painting with ID {request.PaintingId} not found.");
        }

        var added = await _unitOfWork.UserFavoritesRepository.AddFavoritePaintingAsync(
            request.UserId!, request.PaintingId, cancellationToken);

        response.IsFavorite = true;
        response.Message = added ? "Painting added to favorites successfully" : "Painting was already in favorites";
        return response;
    }
}
