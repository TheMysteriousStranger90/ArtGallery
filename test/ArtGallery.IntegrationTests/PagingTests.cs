using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using ArtGallery.IntegrationTests.Infrastructure;
using FluentAssertions;

namespace ArtGallery.IntegrationTests;

[Collection(ApiCollectionDefinition.Name)]
public sealed class PagingTests(ArtGalleryApiFactory factory)
{
    [Theory]
    [InlineData("/api/paintings")]
    [InlineData("/api/artists")]
    public async Task GetList_WithPageIndexZero_ReturnsFirstPage(string url)
    {
        using var client = factory.CreateApiClient();

        using var response = await client.GetAsync($"{url}?pageIndex=0&pageSize=5");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var page = await response.Content.ReadFromJsonAsync<JsonElement>();
        page.GetProperty("pageIndex").GetInt32().Should().Be(1);
    }

    [Theory]
    [InlineData("/api/paintings")]
    [InlineData("/api/artists")]
    public async Task GetList_WithNonPositivePageSize_ReturnsDefaultPageSize(string url)
    {
        using var client = factory.CreateApiClient();

        using var response = await client.GetAsync($"{url}?pageIndex=1&pageSize=-3");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var page = await response.Content.ReadFromJsonAsync<JsonElement>();
        page.GetProperty("pageSize").GetInt32().Should().BePositive();
    }

    [Theory]
    [InlineData("/api/paintings")]
    [InlineData("/api/artists")]
    public async Task GetList_WithHugePageIndex_ReturnsEmptyPage(string url)
    {
        using var client = factory.CreateApiClient();

        using var response = await client.GetAsync($"{url}?pageIndex={int.MaxValue}&pageSize=50");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var page = await response.Content.ReadFromJsonAsync<JsonElement>();
        page.GetProperty("data").GetArrayLength().Should().Be(0);
    }
}
