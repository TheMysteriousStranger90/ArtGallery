using ArtGallery.Application.Contracts;
using ArtGallery.Application.DTOs;
using ArtGallery.Application.Helpers;
using MediatR;

namespace ArtGallery.Application.Features.Trash.Queries;

public sealed class GetTrashQueryHandler(IUnitOfWork unitOfWork)
    : IRequestHandler<GetTrashQuery, Pagination<TrashItemDto>>
{
    private const int MaxPageSize = 50;

    public async Task<Pagination<TrashItemDto>> Handle(GetTrashQuery request, CancellationToken cancellationToken)
    {
        var pageIndex = Math.Max(request.PageIndex, 1);
        var pageSize = Math.Clamp(request.PageSize, 1, MaxPageSize);
        var skip = (int)Math.Min((long)pageSize * (pageIndex - 1), int.MaxValue);

        var items = await unitOfWork.TrashRepository.ListAsync(request.Type, skip, pageSize, cancellationToken);
        var count = await unitOfWork.TrashRepository.CountAsync(request.Type, cancellationToken);

        return new Pagination<TrashItemDto>(pageIndex, pageSize, count, items);
    }
}
