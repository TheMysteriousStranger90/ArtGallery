using ArtGallery.Application.Contracts;
using ArtGallery.Application.Responses;
using MediatR;

namespace ArtGallery.Application.Features.Artists.Commands;

/// <summary>
/// Soft-deletes the artist together with its paintings (a physical delete cascaded to them too).
/// Their images stay on the image host, so the data can be restored.
/// </summary>
public class DeleteArtistCommandHandler : IRequestHandler<DeleteArtistCommand, DeleteArtistCommandResponse>
{
    private readonly IUnitOfWork _unitOfWork;

    public DeleteArtistCommandHandler(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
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

        await _unitOfWork.ArtistRepository.RemoveWithPaintingsAsync(artist, cancellationToken);

        response.Message = $"Artist {artist.FirstName} {artist.LastName} was successfully deleted.";
        return response;
    }
}
