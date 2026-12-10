using ArtGallery.Application.Contracts;
using ArtGallery.Application.Responses;
using MediatR;

namespace ArtGallery.Application.Features.Artists.Commands;

public class
    AddArtistToFavoriteCommandHandler : IRequestHandler<AddArtistToFavoriteCommand, AddArtistToFavoriteCommandResponse>
{
    private readonly IUnitOfWork _unitOfWork;

    public AddArtistToFavoriteCommandHandler(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<AddArtistToFavoriteCommandResponse> Handle(
        AddArtistToFavoriteCommand request, CancellationToken cancellationToken)
    {
        var response = new AddArtistToFavoriteCommandResponse();

        var artist = await _unitOfWork.ArtistRepository.GetByIdAsync(request.ArtistId, cancellationToken);
        if (artist == null)
        {
            return response.NotFound($"Artist with ID {request.ArtistId} not found.");
        }

        var added = await _unitOfWork.UserFavoritesRepository.AddFavoriteArtistAsync(request.UserId!, request.ArtistId,
            cancellationToken);

        response.IsFavorite = true;
        response.Message = added ? "Artist added to favorites successfully" : "Artist was already in favorites";
        return response;
    }
}
