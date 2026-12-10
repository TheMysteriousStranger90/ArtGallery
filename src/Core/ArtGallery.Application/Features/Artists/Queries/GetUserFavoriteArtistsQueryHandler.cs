using ArtGallery.Application.Contracts;
using ArtGallery.Application.DTOs;
using AutoMapper;
using MediatR;

namespace ArtGallery.Application.Features.Artists.Queries;

public class
    GetUserFavoriteArtistsQueryHandler : IRequestHandler<GetUserFavoriteArtistsQuery, UserFavoriteArtistsResponse>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;

    public GetUserFavoriteArtistsQueryHandler(IUnitOfWork unitOfWork, IMapper mapper)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
    }

    public async Task<UserFavoriteArtistsResponse> Handle(GetUserFavoriteArtistsQuery request,
        CancellationToken cancellationToken)
    {
        var favorites = await _unitOfWork.UserFavoritesRepository.GetUserFavoriteArtistsAsync(request.UserId!,
            cancellationToken);

        return new UserFavoriteArtistsResponse
        {
            FavoriteArtists = _mapper.Map<List<ArtistDto>>(favorites.Select(f => f.Artist)),
            Count = favorites.Count
        };
    }
}
