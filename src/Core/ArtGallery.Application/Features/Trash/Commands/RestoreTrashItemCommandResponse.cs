using ArtGallery.Application.DTOs;
using ArtGallery.Application.Responses;

namespace ArtGallery.Application.Features.Trash.Commands;

public sealed class RestoreTrashItemCommandResponse : BaseResponse
{
    public RestoredItemDto? Item { get; set; }
}
