using FluentValidation;

namespace ArtGallery.Application.Features.Authentication.Commands;

public sealed class ExternalAuthCommandValidator : AbstractValidator<ExternalAuthCommand>
{
    public ExternalAuthCommandValidator()
    {
        RuleFor(x => x.Provider)
            .NotEmpty().WithMessage("Provider is required")
            .Equal(ExternalAuthCommand.MicrosoftProvider).WithMessage("Invalid provider");

        RuleFor(x => x.IdToken)
            .NotEmpty().WithMessage("ID token is required");
    }
}
