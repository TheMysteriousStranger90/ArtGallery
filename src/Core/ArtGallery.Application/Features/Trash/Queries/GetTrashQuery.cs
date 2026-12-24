using ArtGallery.Application.DTOs;
using ArtGallery.Application.Helpers;
using ArtGallery.Application.Models;
using MediatR;

namespace ArtGallery.Application.Features.Trash.Queries;

/// <summary>Lists the deleted records of one type, the last deleted first.</summary>
public sealed record GetTrashQuery(TrashType Type, int PageIndex, int PageSize) : IRequest<Pagination<TrashItemDto>>;
