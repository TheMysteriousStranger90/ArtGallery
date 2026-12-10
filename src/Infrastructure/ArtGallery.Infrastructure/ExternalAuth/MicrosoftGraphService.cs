using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using ArtGallery.Application.Contracts.Infrastructure;
using ArtGallery.Application.Models.Authentication;
using Microsoft.Extensions.Logging;

namespace ArtGallery.Infrastructure.ExternalAuth;

/// <summary>
/// Typed client for Microsoft Graph. Its <see cref="HttpClient"/> comes from <c>IHttpClientFactory</c>
/// (see <c>InfrastructureServiceExtensions</c>) with the Graph base address already set.
/// </summary>
public sealed class MicrosoftGraphService(HttpClient httpClient, ILogger<MicrosoftGraphService> logger)
    : IMicrosoftGraphService
{
    public const string BaseAddress = "https://graph.microsoft.com/";

    public async Task<ExternalUserInfo?> GetCurrentUserAsync(string accessToken,
        CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "v1.0/me");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

        using var response = await httpClient.SendAsync(request, cancellationToken);

        if (response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
        {
            logger.LogWarning("Microsoft Graph rejected the access token with status {StatusCode}",
                (int)response.StatusCode);
            return null;
        }

        // Any other failure (Graph unavailable, throttling) is not the caller's fault: let it surface.
        response.EnsureSuccessStatusCode();

        var profile = await response.Content.ReadFromJsonAsync<GraphUser>(cancellationToken);
        var email = string.IsNullOrWhiteSpace(profile?.Mail) ? profile?.UserPrincipalName : profile.Mail;

        if (string.IsNullOrWhiteSpace(profile?.Id) || string.IsNullOrWhiteSpace(email))
        {
            logger.LogWarning("Microsoft Graph profile has no id or email");
            return null;
        }

        return new ExternalUserInfo(profile.Id, email, profile.GivenName ?? string.Empty,
            profile.Surname ?? string.Empty);
    }

    private sealed record GraphUser(
        string? Id,
        string? Mail,
        string? UserPrincipalName,
        string? GivenName,
        string? Surname);
}
