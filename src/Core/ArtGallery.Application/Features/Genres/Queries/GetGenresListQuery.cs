using ArtGallery.Application.DTOs;
using MediatR;

namespace ArtGallery.Application.Features.Genres.Queries;

public sealed record GetGenresListQuery : IRequest<List<GenreDto>>;
