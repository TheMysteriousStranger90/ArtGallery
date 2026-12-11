using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using ArtGallery.Application.DTOs;
using ArtGallery.Application.Features.Museums.Queries;
using ArtGallery.IntegrationTests.Infrastructure;
using FluentAssertions;
using MediatR;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace ArtGallery.IntegrationTests;

/// <summary>
/// Every error response is RFC 9457 ProblemDetails with a stable <c>code</c> extension.
/// </summary>
[Collection(ApiCollectionDefinition.Name)]
public sealed class ProblemDetailsTests(ArtGalleryApiFactory factory)
{
    private const string ProblemJson = "application/problem+json";

    [Fact]
    public async Task GetUnknownRoute_Always_ReturnsNotFoundProblem()
    {
        using var client = factory.CreateApiClient();

        using var response = await client.GetAsync("/api/does-not-exist");

        await AssertProblemAsync(response, HttpStatusCode.NotFound, "not-found");
    }

    [Fact]
    public async Task Authenticate_WithWrongPassword_ReturnsUnauthorizedProblem()
    {
        using var client = factory.CreateApiClient();
        client.DefaultRequestHeaders.Add(TestClientIpStartupFilter.HeaderName, "10.2.0.1");

        using var response = await client.PostAsJsonAsync("/api/account/authenticate",
            new { email = TestUser.Administrator.Email, password = "Wrong-password-1!" });

        var problem = await AssertProblemAsync(response, HttpStatusCode.Unauthorized, "unauthorized");
        problem.GetProperty("detail").GetString().Should().Be("Invalid credentials");
    }

    [Fact]
    public async Task Authenticate_WithMalformedJson_ReturnsValidationFailedProblem()
    {
        using var client = factory.CreateApiClient();
        client.DefaultRequestHeaders.Add(TestClientIpStartupFilter.HeaderName, "10.2.0.3");
        using var body = new StringContent("{ \"email\": ", System.Text.Encoding.UTF8, "application/json");

        using var response = await client.PostAsync("/api/account/authenticate", body);

        var problem = await AssertProblemAsync(response, HttpStatusCode.BadRequest, "validation-failed");
        problem.GetProperty("errors").EnumerateObject().Should().NotBeEmpty();
    }

    [Fact]
    public async Task GetUsers_WithoutToken_ReturnsUnauthorizedProblemWithBearerChallenge()
    {
        using var client = factory.CreateApiClient();

        using var response = await client.GetAsync("/api/users");

        await AssertProblemAsync(response, HttpStatusCode.Unauthorized, "unauthorized");
        response.Headers.WwwAuthenticate.Should().Contain(header => header.Scheme == "Bearer");
    }

    [Fact]
    public async Task GetUsers_WithRegularUserToken_ReturnsForbiddenProblem()
    {
        using var client = factory.CreateApiClient(await factory.GetAccessTokenAsync(TestUser.RegularUser));

        using var response = await client.GetAsync("/api/users");

        await AssertProblemAsync(response, HttpStatusCode.Forbidden, "forbidden");
    }

    [Fact]
    public async Task Authenticate_OverRateLimit_ReturnsTooManyRequestsProblem()
    {
        using var client = factory.CreateApiClient();
        client.DefaultRequestHeaders.Add(TestClientIpStartupFilter.HeaderName, "10.2.0.2");
        for (var attempt = 0; attempt < 5; attempt++)
        {
            using var _ = await client.PostAsJsonAsync("/api/account/authenticate",
                new { email = "nobody@example.com", password = "Not-a-real-password-1!" });
        }

        using var response = await client.PostAsJsonAsync("/api/account/authenticate",
            new { email = "nobody@example.com", password = "Not-a-real-password-1!" });

        await AssertProblemAsync(response, HttpStatusCode.TooManyRequests, "too-many-requests");
        response.Headers.RetryAfter.Should().NotBeNull();
    }

    [Fact]
    public async Task GetMuseums_WhenHandlerThrows_ReturnsInternalErrorProblemWithoutExceptionDetails()
    {
        using var failingHost = factory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
            services.AddTransient<IPipelineBehavior<GetMuseumsListQuery, List<MuseumBriefDto>>,
                FailingMuseumsListBehavior>()));
        using var client = failingHost.CreateClient(new() { BaseAddress = new Uri("https://localhost") });

        using var response = await client.GetAsync("/api/museums");

        var problem = await AssertProblemAsync(response, HttpStatusCode.InternalServerError, "internal-error");
        problem.GetProperty("traceId").GetString().Should().NotBeNullOrEmpty();
        var body = problem.GetRawText();
        body.Should().NotContain(FailureMessage());
        body.Should().NotContain("InvalidOperationException");
    }

    private static string FailureMessage() => FailingMuseumsListBehavior.FailureMessage;

    private static async Task<JsonElement> AssertProblemAsync(HttpResponseMessage response,
        HttpStatusCode expectedStatus, string expectedCode)
    {
        response.StatusCode.Should().Be(expectedStatus);
        response.Content.Headers.ContentType?.MediaType.Should().Be(ProblemJson);

        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        problem.GetProperty("status").GetInt32().Should().Be((int)expectedStatus);
        problem.GetProperty("code").GetString().Should().Be(expectedCode);
        return problem;
    }
}
