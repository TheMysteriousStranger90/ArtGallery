using ArtGallery.Application.Contracts;
using ArtGallery.Application.DTOs;
using ArtGallery.Application.Specifications;
using ArtGallery.Domain.Entities;
using AutoMapper;
using MediatR;

namespace ArtGallery.Application.Features.Genres.Queries;

public sealed class GetGenresListQueryHandler(IUnitOfWork unitOfWork, IMapper mapper)
    : IRequestHandler<GetGenresListQuery, List<GenreDto>>
{
    public async Task<List<GenreDto>> Handle(GetGenresListQuery request, CancellationToken cancellationToken)
    {
        var spec = new BaseSpecification<Genre>();
        spec.AddOrderBy(genre => genre.Name);

        var genres = await unitOfWork.Repository<Genre>().ListAsync(spec, cancellationToken);
        return mapper.Map<List<GenreDto>>(genres);
    }
}
