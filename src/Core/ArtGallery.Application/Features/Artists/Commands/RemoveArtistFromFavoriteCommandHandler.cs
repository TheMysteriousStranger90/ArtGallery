using ArtGallery.Application.Contracts;
using ArtGallery.Application.Responses;
using MediatR;

namespace ArtGallery.Application.Features.Artists.Commands;

public class RemoveArtistFromFavoriteCommandHandler
    : IRequestHandler<RemoveArtistFromFavoriteCommand, RemoveArtistFromFavoriteCommandResponse>
{
    private readonly IUnitOfWork _unitOfWork;

    public RemoveArtistFromFavoriteCommandHandler(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<RemoveArtistFromFavoriteCommandResponse> Handle(
        RemoveArtistFromFavoriteCommand request, CancellationToken cancellationToken)
    {
        var response = new RemoveArtistFromFavoriteCommandResponse();

        var removed = await _unitOfWork.UserFavoritesRepository
            .RemoveFavoriteArtistAsync(request.UserId!, request.ArtistId, cancellationToken);
        if (!removed)
        {
            return response.NotFound("The artist is not in your favorites.");
        }

        response.Message = "Artist removed from favorites successfully";
        return response;
    }
}
