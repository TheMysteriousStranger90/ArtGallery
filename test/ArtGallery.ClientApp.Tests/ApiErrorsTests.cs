using ArtGallery.ClientApp.Services;
using FluentAssertions;

namespace ArtGallery.ClientApp.Tests;

public sealed class ApiErrorsTests
{
    private static readonly Dictionary<string, IEnumerable<string>> NoHeaders = [];

    [Fact]
    public void Describe_ValidationProblem_JoinsTheMessages()
    {
        var problem = new HttpValidationProblemDetails
        {
            Errors = new Dictionary<string, ICollection<string>>
            {
                ["Title"] = ["Title is required."],
                ["ArtistId"] = ["Artist is required."]
            }
        };

        ApiErrors.Describe(new ApiException<HttpValidationProblemDetails>("Bad Request", 400, "", NoHeaders, problem, null))
            .Should().Be("Title is required. Artist is required.");
    }

    [Fact]
    public void Describe_ProblemWithDetail_ReturnsTheDetail()
    {
        var problem = new ProblemDetails { Detail = "Painting is already in the exhibition." };

        ApiErrors.Describe(new ApiException<ProblemDetails>("Conflict", 409, "", NoHeaders, problem, null))
            .Should().Be("Painting is already in the exhibition.");
    }

    [Theory]
    [InlineData(401, "Your session has ended. Sign in again.")]
    [InlineData(403, "Your account does not have permission to do this.")]
    [InlineData(404, "This record no longer exists.")]
    [InlineData(500, "The server could not complete the request. Try again in a moment.")]
    public void Describe_WithoutProblem_ExplainsTheStatus(int status, string expected)
    {
        ApiErrors.Describe(new ApiException("raw technical text", status, "", NoHeaders, null)).Should().Be(expected);
    }
}
