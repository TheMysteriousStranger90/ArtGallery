using ArtGallery.Application.Models;
using MediatR;

namespace ArtGallery.Application.Features.Trash.Commands;

public sealed record RestoreTrashItemCommand(TrashType Type, Guid Id) : IRequest<RestoreTrashItemCommandResponse>;
