using FluentValidation;

namespace ArtGallery.Application.Features.Trash.Commands;

public sealed class RestoreTrashItemCommandValidator : AbstractValidator<RestoreTrashItemCommand>
{
    public RestoreTrashItemCommandValidator()
    {
        RuleFor(command => command.Type).IsInEnum();
        RuleFor(command => command.Id).NotEmpty();
    }
}
