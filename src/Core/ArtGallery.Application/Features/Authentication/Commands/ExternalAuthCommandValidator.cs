using FluentValidation;

namespace ArtGallery.Application.Features.Authentication.Commands;

public sealed class ExternalAuthCommandValidator : AbstractValidator<ExternalAuthCommand>
{
    public ExternalAuthCommandValidator()
    {
        RuleFor(x => x.Provider)
            .NotEmpty().WithMessage("Provider is required")
            .Equal(ExternalAuthCommand.MicrosoftProvider).WithMessage("Invalid provider");

        RuleFor(x => x.AccessToken)
            .NotEmpty().WithMessage("Access token is required");
    }
}
