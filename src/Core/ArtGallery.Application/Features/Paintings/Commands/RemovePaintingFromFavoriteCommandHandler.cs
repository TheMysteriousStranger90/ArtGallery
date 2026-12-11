using ArtGallery.Application.Contracts;
using ArtGallery.Application.Responses;
using MediatR;

namespace ArtGallery.Application.Features.Paintings.Commands;

public class RemovePaintingFromFavoriteCommandHandler
    : IRequestHandler<RemovePaintingFromFavoriteCommand, RemovePaintingFromFavoriteCommandResponse>
{
    private readonly IUnitOfWork _unitOfWork;

    public RemovePaintingFromFavoriteCommandHandler(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<RemovePaintingFromFavoriteCommandResponse> Handle(
        RemovePaintingFromFavoriteCommand request, CancellationToken cancellationToken)
    {
        var response = new RemovePaintingFromFavoriteCommandResponse();

        var removed = await _unitOfWork.UserFavoritesRepository
            .RemoveFavoritePaintingAsync(request.UserId!, request.PaintingId, cancellationToken);
        if (!removed)
        {
            return response.NotFound("The painting is not in your favorites.");
        }

        response.Message = "Painting removed from favorites successfully";
        return response;
    }
}
