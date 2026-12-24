using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using ArtGallery.Application.Contracts.Infrastructure;
using ArtGallery.Infrastructure.Image;
using ArtGallery.IntegrationTests.Infrastructure;
using FluentAssertions;

namespace ArtGallery.IntegrationTests;

/// <summary>
/// Editing a painting or an artist: the image is optional. Without a new file the current image stays,
/// it can be replaced, and it can be removed.
/// </summary>
[Collection(ApiCollectionDefinition.Name)]
public sealed class ImageEditingTests(ArtGalleryApiFactory factory)
{
    [Fact]
    public async Task UpdatePainting_WithoutNewImage_KeepsTheCurrentImage()
    {
        using var client = await CreateAdminClientAsync();
        var artistId = await GetSeededArtistIdAsync(client);
        var created = await SendAsync(client, HttpMethod.Post, "/api/paintings", PaintingForm(artistId, withImage: true));
        var id = created.GetProperty("id").GetGuid();

        var updated = await SendAsync(client, HttpMethod.Put, $"/api/paintings/{id}",
            PaintingForm(artistId, id, title: "Renamed"));

        updated.GetProperty("title").GetString().Should().Be("Renamed");
        updated.GetProperty("imageUrl").GetString().Should().Be(created.GetProperty("imageUrl").GetString())
            .And.StartWith("https://images.test/");
    }

    [Fact]
    public async Task UpdatePainting_WithNewImage_ReplacesAndDeletesTheOldOne()
    {
        using var client = await CreateAdminClientAsync();
        var artistId = await GetSeededArtistIdAsync(client);
        var created = await SendAsync(client, HttpMethod.Post, "/api/paintings", PaintingForm(artistId, withImage: true));
        var id = created.GetProperty("id").GetGuid();
        var oldUrl = created.GetProperty("imageUrl").GetString()!;

        var updated = await SendAsync(client, HttpMethod.Put, $"/api/paintings/{id}",
            PaintingForm(artistId, id, withImage: true, keepExistingImage: false));

        updated.GetProperty("imageUrl").GetString().Should().StartWith("https://images.test/").And.NotBe(oldUrl);
        factory.Images.DeletedPublicIds.Should().Contain(oldUrl["https://images.test/".Length..]);
    }

    [Fact]
    public async Task UpdatePainting_RemovingTheImage_LeavesThePaintingWithoutImage()
    {
        using var client = await CreateAdminClientAsync();
        var artistId = await GetSeededArtistIdAsync(client);
        var created = await SendAsync(client, HttpMethod.Post, "/api/paintings", PaintingForm(artistId, withImage: true));
        var id = created.GetProperty("id").GetGuid();

        var updated = await SendAsync(client, HttpMethod.Put, $"/api/paintings/{id}",
            PaintingForm(artistId, id, keepExistingImage: false));

        updated.GetProperty("imageUrl").GetString().Should().BeNullOrEmpty();
    }

    [Fact]
    public async Task UploadingImages_OfPaintingsAndArtists_StoresThemAsPaintingsAndPortraits()
    {
        using var client = await CreateAdminClientAsync();
        var artistId = await GetSeededArtistIdAsync(client);

        var painting = await SendAsync(client, HttpMethod.Post, "/api/paintings", PaintingForm(artistId, withImage: true));
        var id = painting.GetProperty("id").GetGuid();
        var replaced = await SendAsync(client, HttpMethod.Put, $"/api/paintings/{id}",
            PaintingForm(artistId, id, withImage: true));
        var artistForm = await SendAsync(client, HttpMethod.Post, "/api/artists", ArtistForm(withImage: true));
        var artist = await client.GetFromJsonAsync<JsonElement>($"/api/artists/{artistForm.GetProperty("id").GetGuid()}");

        painting.GetProperty("imageUrl").GetString().Should().StartWith("https://images.test/Painting/");
        replaced.GetProperty("imageUrl").GetString().Should().StartWith("https://images.test/Painting/");
        artist.GetProperty("pictureUrl").GetString().Should().StartWith("https://images.test/Portrait/");
    }

    [Theory]
    [InlineData(ImageKind.Painting, "c_limit,h_2000,w_2000")]
    [InlineData(ImageKind.Portrait, "c_fill,g_face,h_500,w_500")]
    public void Transformation_OfEachKind_CropsOnlyPortraits(ImageKind kind, string expected)
    {
        ImageTransformations.For(kind).Generate().Should().Be(expected);
    }

    [Fact]
    public async Task CreatePainting_WithoutOptionalFields_ReturnsCreated()
    {
        using var client = await CreateAdminClientAsync();
        var form = PaintingForm(await GetSeededArtistIdAsync(client), dimensions: null);

        using var response = await client.PostAsync("/api/paintings", form);

        response.StatusCode.Should().Be(HttpStatusCode.Created);
    }

    [Fact]
    public async Task UpdateArtist_WithoutNewImage_KeepsTheCurrentImage()
    {
        using var client = await CreateAdminClientAsync();
        var id = (await SendAsync(client, HttpMethod.Post, "/api/artists", ArtistForm(withImage: true)))
            .GetProperty("id").GetGuid();
        var before = await client.GetFromJsonAsync<JsonElement>($"/api/artists/{id}");

        await SendAsync(client, HttpMethod.Put, $"/api/artists/{id}", ArtistForm(id, firstName: "Renamed"));

        var after = await client.GetFromJsonAsync<JsonElement>($"/api/artists/{id}");
        after.GetProperty("firstName").GetString().Should().Be("Renamed");
        after.GetProperty("pictureUrl").GetString().Should().Be(before.GetProperty("pictureUrl").GetString())
            .And.StartWith("https://images.test/");
    }

    [Fact]
    public async Task UpdateArtist_RemovingTheImage_LeavesTheArtistWithoutImage()
    {
        using var client = await CreateAdminClientAsync();
        var id = (await SendAsync(client, HttpMethod.Post, "/api/artists", ArtistForm(withImage: true)))
            .GetProperty("id").GetGuid();

        await SendAsync(client, HttpMethod.Put, $"/api/artists/{id}", ArtistForm(id, keepExistingImage: false));

        var after = await client.GetFromJsonAsync<JsonElement>($"/api/artists/{id}");
        after.GetProperty("pictureUrl").GetString().Should().BeNullOrEmpty();
    }

    [Fact]
    public async Task CreateAndUpdateArtist_WithOnlyTheName_Succeeds()
    {
        using var client = await CreateAdminClientAsync();

        var created = await SendAsync(client, HttpMethod.Post, "/api/artists", ArtistForm());
        var id = created.GetProperty("id").GetGuid();
        var updated = await SendAsync(client, HttpMethod.Put, $"/api/artists/{id}", ArtistForm(id, "Still"));

        updated.GetProperty("firstName").GetString().Should().Be("Still");
    }

    [Fact]
    public async Task UpdateArtist_WithDatesInTheClientsFormat_SavesTheDates()
    {
        using var client = await CreateAdminClientAsync();
        var id = (await SendAsync(client, HttpMethod.Post, "/api/artists", ArtistForm())).GetProperty("id").GetGuid();
        var form = ArtistForm(id);
        // The generated client writes DateTimeOffset values with the invariant culture (month first).
        form.Add(new StringContent("07/29/1817 00:00:00 +02:02"), "BirthDate");
        form.Add(new StringContent("05/05/1900 00:00:00 +02:02"), "DeathDate");

        await SendAsync(client, HttpMethod.Put, $"/api/artists/{id}", form);

        var after = await client.GetFromJsonAsync<JsonElement>($"/api/artists/{id}");
        after.GetProperty("birthDate").GetString().Should().StartWith("1817-07-29");
        after.GetProperty("deathDate").GetString().Should().StartWith("1900-05-05");
    }

    [Fact]
    public async Task UpdateArtist_WithBiographyWithoutReferences_SavesTheBiography()
    {
        using var client = await CreateAdminClientAsync();
        var id = (await SendAsync(client, HttpMethod.Post, "/api/artists", ArtistForm())).GetProperty("id").GetGuid();
        var form = ArtistForm(id);
        form.Add(new StringContent("Painted a lot."), "Biography.Content");
        form.Add(new StringContent("A painter."), "Biography.ShortDescription");

        await SendAsync(client, HttpMethod.Put, $"/api/artists/{id}", form);

        var after = await client.GetFromJsonAsync<JsonElement>($"/api/artists/{id}");
        after.GetProperty("biography").GetProperty("content").GetString().Should().Be("Painted a lot.");
    }

    private static async Task<JsonElement> SendAsync(HttpClient client, HttpMethod method, string url,
        MultipartFormDataContent form)
    {
        using var request = new HttpRequestMessage(method, url) { Content = form };
        using var response = await client.SendAsync(request);
        var body = await response.Content.ReadAsStringAsync();
        response.IsSuccessStatusCode.Should().BeTrue("the API answered {0}: {1}", response.StatusCode, body);
        return JsonSerializer.Deserialize<JsonElement>(body);
    }

    private async Task<HttpClient> CreateAdminClientAsync() =>
        factory.CreateApiClient(await factory.GetAccessTokenAsync(TestUser.Administrator));

    private static async Task<Guid> GetSeededArtistIdAsync(HttpClient client)
    {
        var page = await client.GetFromJsonAsync<JsonElement>("/api/artists?pageIndex=1&pageSize=1");
        return page.GetProperty("data")[0].GetProperty("id").GetGuid();
    }

    private static MultipartFormDataContent PaintingForm(Guid artistId, Guid? id = null, string title = "With image",
        string? dimensions = "50 x 40 cm", bool withImage = false, bool keepExistingImage = true)
    {
        var form = new MultipartFormDataContent
        {
            { new StringContent(title), "Title" },
            { new StringContent("Painted by the integration tests."), "Description" },
            { new StringContent("1900"), "CreationYear" },
            { new StringContent("Oil on canvas"), "Medium" },
            { new StringContent("Oil"), "PaintType" },
            { new StringContent(artistId.ToString()), "ArtistId" }
        };

        if (dimensions is not null)
        {
            form.Add(new StringContent(dimensions), "Dimensions");
        }

        AddEditFields(form, id, withImage, keepExistingImage);
        return form;
    }

    private static MultipartFormDataContent ArtistForm(Guid? id = null, string firstName = "Only",
        bool withImage = false, bool keepExistingImage = true)
    {
        var form = new MultipartFormDataContent
        {
            { new StringContent(firstName), "FirstName" },
            { new StringContent("Name"), "LastName" }
        };

        AddEditFields(form, id, withImage, keepExistingImage);
        return form;
    }

    private static void AddEditFields(MultipartFormDataContent form, Guid? id, bool withImage, bool keepExistingImage)
    {
        if (id is not null)
        {
            form.Add(new StringContent(id.Value.ToString()), "Id");
            form.Add(new StringContent(keepExistingImage.ToString()), "KeepExistingImage");
        }

        if (withImage)
        {
            form.Add(new ByteArrayContent([1, 2, 3]), "Image", "image.png");
        }
    }
}
