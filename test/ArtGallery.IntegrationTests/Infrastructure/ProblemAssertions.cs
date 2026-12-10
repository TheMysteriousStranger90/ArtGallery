using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;

namespace ArtGallery.IntegrationTests.Infrastructure;

public static class ProblemAssertions
{
    public const string ProblemJson = "application/problem+json";

    /// <summary>
    /// Asserts an RFC 9457 ProblemDetails response with the given status and <c>code</c> extension.
    /// </summary>
    public static async Task<JsonElement> ShouldBeProblemAsync(this HttpResponseMessage response,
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
