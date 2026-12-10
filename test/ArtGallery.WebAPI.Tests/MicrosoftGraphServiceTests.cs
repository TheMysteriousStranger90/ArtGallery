using System.Net;
using System.Text;
using ArtGallery.Infrastructure.ExternalAuth;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;

namespace ArtGallery.WebAPI.Tests;

public sealed class MicrosoftGraphServiceTests
{
    [Fact]
    public async Task GetCurrentUserAsync_WithMailInProfile_ReturnsProfileWithMail()
    {
        var service = CreateService(HttpStatusCode.OK,
            """{ "id": "ms-1", "mail": "anna@example.com", "userPrincipalName": "anna@contoso.com", "givenName": "Anna", "surname": "Ivanova" }""");

        var user = await service.GetCurrentUserAsync("token", CancellationToken.None);

        user.Should().NotBeNull();
        user!.ExternalId.Should().Be("ms-1");
        user.Email.Should().Be("anna@example.com");
        user.FirstName.Should().Be("Anna");
        user.LastName.Should().Be("Ivanova");
    }

    [Fact]
    public async Task GetCurrentUserAsync_WithoutMail_FallsBackToUserPrincipalName()
    {
        var service = CreateService(HttpStatusCode.OK,
            """{ "id": "ms-2", "mail": null, "userPrincipalName": "boris@contoso.com" }""");

        var user = await service.GetCurrentUserAsync("token", CancellationToken.None);

        user!.Email.Should().Be("boris@contoso.com");
    }

    [Fact]
    public async Task GetCurrentUserAsync_WhenGraphRejectsToken_ReturnsNull()
    {
        var service = CreateService(HttpStatusCode.Unauthorized, """{ "error": { "code": "InvalidAuthenticationToken" } }""");

        var user = await service.GetCurrentUserAsync("expired-token", CancellationToken.None);

        user.Should().BeNull();
    }

    [Fact]
    public async Task GetCurrentUserAsync_WhenGraphIsUnavailable_Throws()
    {
        var service = CreateService(HttpStatusCode.ServiceUnavailable, "{}");

        var act = () => service.GetCurrentUserAsync("token", CancellationToken.None);

        await act.Should().ThrowAsync<HttpRequestException>();
    }

    [Fact]
    public async Task GetCurrentUserAsync_Always_SendsTokenAsBearerToMe()
    {
        var handler = new StubHandler(HttpStatusCode.OK, """{ "id": "ms-3", "mail": "c@example.com" }""");
        var service = CreateService(handler);

        await service.GetCurrentUserAsync("the-token", CancellationToken.None);

        handler.LastRequest!.RequestUri.Should().Be(new Uri("https://graph.microsoft.com/v1.0/me"));
        handler.LastRequest.Headers.Authorization!.Scheme.Should().Be("Bearer");
        handler.LastRequest.Headers.Authorization.Parameter.Should().Be("the-token");
    }

    private static MicrosoftGraphService CreateService(HttpStatusCode status, string json)
    {
        return CreateService(new StubHandler(status, json));
    }

    private static MicrosoftGraphService CreateService(StubHandler handler)
    {
        var client = new HttpClient(handler) { BaseAddress = new Uri(MicrosoftGraphService.BaseAddress) };
        return new MicrosoftGraphService(client, NullLogger<MicrosoftGraphService>.Instance);
    }

    private sealed class StubHandler(HttpStatusCode status, string json) : HttpMessageHandler
    {
        public HttpRequestMessage? LastRequest { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            LastRequest = request;
            return Task.FromResult(new HttpResponseMessage(status)
            {
                Content = new StringContent(json, Encoding.UTF8, "application/json")
            });
        }
    }
}
