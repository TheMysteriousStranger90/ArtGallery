using ArtGallery.Application.Models.Authentication;
using MediatR;

namespace ArtGallery.Application.Features.Authentication.Commands;

/// <summary>
/// Signs in with an external provider's ID token. The user's identity (id, email, name) comes from
/// the validated token, never from other fields of the request.
/// </summary>
public class ExternalAuthCommand : IRequest<ExternalAuthResponse>
{
    public const string MicrosoftProvider = "Microsoft";

    public string? Provider { get; set; }
    public string? IdToken { get; set; }
}
