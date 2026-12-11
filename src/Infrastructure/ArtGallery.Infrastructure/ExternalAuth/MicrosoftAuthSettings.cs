namespace ArtGallery.Infrastructure.ExternalAuth;

/// <summary>Settings of the "MicrosoftAuth" section.</summary>
public sealed class MicrosoftAuthSettings
{
    public const string SectionName = "MicrosoftAuth";

    /// <summary>
    /// Application (client) id of the app registration the client signs in with. ID tokens must be
    /// issued to it. Without it, Microsoft sign-in is refused.
    /// </summary>
    public string ClientId { get; set; } = string.Empty;
}
