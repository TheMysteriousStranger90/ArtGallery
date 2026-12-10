using ArtGallery.Application.Models.Authentication;
using MediatR;

namespace ArtGallery.Application.Features.Authentication.Commands;

/// <summary>
/// Signs in with an external provider's access token. The user's identity (id, email, name) is
/// resolved by the API from the provider, never taken from the request.
/// </summary>
public class ExternalAuthCommand : IRequest<ExternalAuthResponse>
{
    public const string MicrosoftProvider = "Microsoft";

    public string? Provider { get; set; }
    public string? AccessToken { get; set; }
}
