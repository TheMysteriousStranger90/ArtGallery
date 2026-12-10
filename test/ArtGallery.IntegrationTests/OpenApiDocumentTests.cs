using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using ArtGallery.IntegrationTests.Infrastructure;
using FluentAssertions;
using Microsoft.AspNetCore.Hosting;

namespace ArtGallery.IntegrationTests;

/// <summary>
/// The OpenAPI document is served in Development only, and the Blazor client's NSwag code is generated
/// from it, so its shape must survive Swashbuckle upgrades.
/// </summary>
[Collection(ApiCollectionDefinition.Name)]
public sealed class OpenApiDocumentTests(ArtGalleryApiFactory factory)
{
    private const string DocumentUrl = "/docs/v1/docs.json";

    [Fact]
    public async Task GetOpenApiDocument_InDevelopment_ReturnsOpenApi3Document()
    {
        using var client = CreateDevelopmentClient();

        using var response = await client.GetAsync(DocumentUrl);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var document = await response.Content.ReadFromJsonAsync<JsonElement>();
        document.GetProperty("openapi").GetString().Should().StartWith("3.");
        document.GetProperty("info").GetProperty("title").GetString().Should().Be("Art Gallery API");
    }

    [Fact]
    public async Task GetOpenApiDocument_InDevelopment_DescribesJwtBearerSecurity()
    {
        using var client = CreateDevelopmentClient();

        var document = await client.GetFromJsonAsync<JsonElement>(DocumentUrl);

        var scheme = document.GetProperty("components").GetProperty("securitySchemes").GetProperty("Bearer");
        scheme.GetProperty("type").GetString().Should().Be("http");
        scheme.GetProperty("scheme").GetString().Should().Be("bearer");
        document.GetProperty("security").EnumerateArray()
            .Any(requirement => requirement.TryGetProperty("Bearer", out var _))
            .Should().BeTrue("all operations require the Bearer scheme");
    }

    [Fact]
    public async Task GetOpenApiDocument_InDevelopment_ListsEveryControllerEndpoint()
    {
        using var client = CreateDevelopmentClient();

        var document = await client.GetFromJsonAsync<JsonElement>(DocumentUrl);

        var operations = document.GetProperty("paths").EnumerateObject()
            .SelectMany(path => path.Value.EnumerateObject().Select(method => $"{method.Name} {path.Name}"))
            .ToList();
        operations.Should().Contain([
            "get /api/Paintings",
            "get /api/Paintings/{id}",
            "post /api/Account/authenticate",
            "post /api/Account/microsoft-auth",
            "get /api/Users/me"
        ]);
        operations.Should().HaveCount(44);
    }

    [Fact]
    public async Task GetOpenApiDocument_InDevelopment_KeepsQueryParameterDefaults()
    {
        using var client = CreateDevelopmentClient();

        var document = await client.GetFromJsonAsync<JsonElement>(DocumentUrl);

        var pageSize = document.GetProperty("paths").GetProperty("/api/Paintings").GetProperty("get")
            .GetProperty("parameters").EnumerateArray()
            .Single(parameter => parameter.GetProperty("name").GetString() == "pageSize");
        pageSize.GetProperty("in").GetString().Should().Be("query");
        pageSize.GetProperty("schema").GetProperty("default").GetInt32().Should().Be(9);
    }

    private HttpClient CreateDevelopmentClient()
    {
        return factory.WithWebHostBuilder(builder => builder.UseEnvironment("Development"))
            .CreateClient(new() { BaseAddress = new Uri("https://localhost") });
    }
}
