using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using ArtGallery.IntegrationTests.Infrastructure;
using FluentAssertions;

namespace ArtGallery.IntegrationTests;

[Collection(ApiCollectionDefinition.Name)]
public sealed class PagingTests(ArtGalleryApiFactory factory)
{
    [Fact]
    public async Task GetPaintings_SortedByValueWithTies_ReturnsEveryPaintingOnExactlyOnePage()
    {
        using var client = factory.CreateApiClient();
        var ids = new List<Guid>();
        var total = 0;

        for (var pageIndex = 1; pageIndex <= 50; pageIndex++)
        {
            var page = await client.GetFromJsonAsync<JsonElement>(
                $"/api/paintings?sort=painttype&pageSize=4&pageIndex={pageIndex}");
            total = page.GetProperty("count").GetInt32();
            var data = page.GetProperty("data");
            if (data.GetArrayLength() == 0)
            {
                break;
            }

            ids.AddRange(data.EnumerateArray().Select(p => p.GetProperty("id").GetGuid()));
        }

        ids.Should().OnlyHaveUniqueItems().And.HaveCount(total);
    }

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
