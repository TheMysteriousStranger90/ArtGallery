using ArtGallery.Application.Responses;

namespace ArtGallery.Application.Models.Authentication;

public class RegistrationResponse : BaseResponse
{
    public string Id { get; set; } = string.Empty;
    public string UserName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Token { get; set; } = string.Empty;
}
