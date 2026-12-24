using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using ArtGallery.IntegrationTests.Infrastructure;
using FluentAssertions;

namespace ArtGallery.IntegrationTests;

/// <summary>Exhibitions as an iCalendar file: one of them, or everything that has not ended.</summary>
[Collection(ApiCollectionDefinition.Name)]
public sealed class ExhibitionCalendarFileTests(ArtGalleryApiFactory factory)
{
    [Fact]
    public async Task GetCalendar_ContainsOnlyExhibitionsThatHaveNotEnded()
    {
        using var admin = factory.CreateApiClient(await factory.GetAccessTokenAsync(TestUser.Administrator));
        using var guest = factory.CreateApiClient();
        var today = DateTime.UtcNow.Date;
        var past = await CreateExhibitionAsync(admin, today.AddDays(-20), today.AddDays(-1));
        var current = await CreateExhibitionAsync(admin, today.AddDays(-5), today);
        var upcoming = await CreateExhibitionAsync(admin, today.AddDays(30), today.AddDays(60));
        var deleted = await CreateExhibitionAsync(admin, today.AddDays(30), today.AddDays(60));
        await DeleteAsync(admin, deleted);

        using var response = await guest.GetAsync("/api/exhibitions/calendar.ics");
        var calendar = await response.Content.ReadAsStringAsync();
        await DeleteAsync(admin, past, current, upcoming);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        response.Content.Headers.ContentType!.ToString().Should().Be("text/calendar; charset=utf-8");
        response.Content.Headers.ContentDisposition!.FileName.Should().Be("art-gallery-exhibitions.ics");
        calendar.Should().Contain($"UID:{current}").And.Contain($"UID:{upcoming}");
        calendar.Should().NotContain($"UID:{past}").And.NotContain($"UID:{deleted}");
    }

    [Fact]
    public async Task GetCalendarOfOneExhibition_ReturnsAFileNamedAfterIt()
    {
        using var admin = factory.CreateApiClient(await factory.GetAccessTokenAsync(TestUser.Administrator));
        using var guest = factory.CreateApiClient();
        var id = await CreateExhibitionAsync(admin, new DateTime(2020, 1, 1), new DateTime(2020, 1, 31));

        using var response = await guest.GetAsync($"/api/exhibitions/{id}/calendar.ics");
        var calendar = await response.Content.ReadAsStringAsync();
        await DeleteAsync(admin, id);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        response.Content.Headers.ContentDisposition!.FileNameStar.Should().Be("Выставка.ics");
        calendar.Should().Contain("SUMMARY:Выставка").And.Contain("DTEND;VALUE=DATE:20200201");
        calendar.Split("BEGIN:VEVENT").Should().HaveCount(2);
    }

    [Fact]
    public async Task GetCalendarOfOneExhibition_WithUnknownId_ReturnsNotFoundProblem()
    {
        using var client = factory.CreateApiClient();

        using var response = await client.GetAsync($"/api/exhibitions/{Guid.NewGuid()}/calendar.ics");

        await response.ShouldBeProblemAsync(HttpStatusCode.NotFound, "not-found");
    }

    private static async Task<Guid> CreateExhibitionAsync(HttpClient admin, DateTime start, DateTime end)
    {
        using var response = await admin.PostAsJsonAsync("/api/exhibitions", new
        {
            title = "Выставка",
            description = "Created by the calendar tests.",
            startDate = DateTime.SpecifyKind(start, DateTimeKind.Utc),
            endDate = DateTime.SpecifyKind(end, DateTimeKind.Utc),
            externalVenueAddress = "1 Test Street"
        });
        response.StatusCode.Should().Be(HttpStatusCode.Created);
        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
    }

    private static async Task DeleteAsync(HttpClient admin, params Guid[] ids)
    {
        foreach (var id in ids)
        {
            using var response = await admin.DeleteAsync($"/api/exhibitions/{id}");
        }
    }
}
