using ArtGallery.Application.Contracts;
using ArtGallery.Application.DTOs;
using ArtGallery.Application.Models;
using ArtGallery.Application.Responses;
using ArtGallery.Domain.Common;
using ArtGallery.Domain.Entities;
using MediatR;

namespace ArtGallery.Application.Features.Trash.Commands;

/// <summary>
/// Brings a deleted record back. Its images, tags, favorites and other links were only hidden,
/// so they return with it.
/// </summary>
public sealed class RestoreTrashItemCommandHandler(IUnitOfWork unitOfWork)
    : IRequestHandler<RestoreTrashItemCommand, RestoreTrashItemCommandResponse>
{
    public async Task<RestoreTrashItemCommandResponse> Handle(RestoreTrashItemCommand request,
        CancellationToken cancellationToken)
    {
        var validationResult = await new RestoreTrashItemCommandValidator().ValidateAsync(request, cancellationToken);
        if (!validationResult.IsValid)
        {
            return new RestoreTrashItemCommandResponse()
                .ValidationFailed(validationResult.Errors.Select(error => error.ErrorMessage));
        }

        return request.Type switch
        {
            TrashType.Artist => await RestoreArtistAsync(request.Id, cancellationToken),
            TrashType.Painting => await RestorePaintingAsync(request.Id, cancellationToken),
            TrashType.Tag => await RestoreTagAsync(request.Id, cancellationToken),
            _ => await RestoreExhibitionAsync(request.Id, cancellationToken)
        };
    }

    // The paintings deleted together with the artist return too; those deleted before stay in the trash.
    private async Task<RestoreTrashItemCommandResponse> RestoreArtistAsync(Guid id, CancellationToken cancellationToken)
    {
        var artist = await unitOfWork.TrashRepository.GetDeletedAsync<Artist>(id, cancellationToken);
        if (artist is null)
        {
            return NotInTrash("Artist", id);
        }

        var paintings = await unitOfWork.TrashRepository.GetPaintingsDeletedWithArtistAsync(artist, cancellationToken);
        return await RestoreAsync($"{artist.FirstName} {artist.LastName}", [artist, .. paintings], paintings.Count,
            cancellationToken);
    }

    private async Task<RestoreTrashItemCommandResponse> RestorePaintingAsync(Guid id, CancellationToken cancellationToken)
    {
        var painting = await unitOfWork.TrashRepository.GetDeletedAsync<Painting>(id, cancellationToken);
        if (painting is null)
        {
            return NotInTrash("Painting", id);
        }

        if (await unitOfWork.ArtistRepository.GetByIdAsync(painting.ArtistId, cancellationToken) is null)
        {
            return new RestoreTrashItemCommandResponse().Conflict(ErrorCodes.TrashArtistDeleted,
                "The artist of this painting is deleted. Restore the artist first.");
        }

        return await RestoreAsync(painting.Title, [painting], paintingsCount: 0, cancellationToken);
    }

    private async Task<RestoreTrashItemCommandResponse> RestoreExhibitionAsync(Guid id,
        CancellationToken cancellationToken)
    {
        var exhibition = await unitOfWork.TrashRepository.GetDeletedAsync<Exhibition>(id, cancellationToken);

        return exhibition is null
            ? NotInTrash("Exhibition", id)
            : await RestoreAsync(exhibition.Title, [exhibition], paintingsCount: 0, cancellationToken);
    }

    private async Task<RestoreTrashItemCommandResponse> RestoreTagAsync(Guid id, CancellationToken cancellationToken)
    {
        var tag = await unitOfWork.TrashRepository.GetDeletedAsync<Tag>(id, cancellationToken);
        if (tag is null)
        {
            return NotInTrash("Tag", id);
        }

        if (await unitOfWork.TagRepository.GetTagByNameAsync(tag.Name, cancellationToken) is not null)
        {
            return new RestoreTrashItemCommandResponse().Conflict(ErrorCodes.TagNameTaken,
                $"A tag with the name '{tag.Name}' already exists. Rename or delete it first.");
        }

        return await RestoreAsync(tag.Name, [tag], paintingsCount: 0, cancellationToken);
    }

    private async Task<RestoreTrashItemCommandResponse> RestoreAsync(string name, IEnumerable<ISoftDeletable> entities,
        int paintingsCount, CancellationToken cancellationToken)
    {
        foreach (var entity in entities)
        {
            entity.IsDeleted = false;
        }

        await unitOfWork.CompleteAsync(cancellationToken);
        return new RestoreTrashItemCommandResponse { Item = new RestoredItemDto(name, paintingsCount) };
    }

    private static RestoreTrashItemCommandResponse NotInTrash(string kind, Guid id) =>
        new RestoreTrashItemCommandResponse().NotFound($"{kind} with ID {id} is not in the trash.");
}
