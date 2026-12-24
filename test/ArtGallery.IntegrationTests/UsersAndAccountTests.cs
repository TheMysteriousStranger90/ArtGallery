using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using ArtGallery.IntegrationTests.Infrastructure;
using FluentAssertions;

namespace ArtGallery.IntegrationTests;

[Collection(ApiCollectionDefinition.Name)]
public sealed class UsersAndAccountTests(ArtGalleryApiFactory factory)
{
    [Fact]
    public async Task Register_WithNewEmail_ReturnsToken()
    {
        using var client = CreateClientWithOwnIp();

        using var response = await client.PostAsJsonAsync("/api/account/register", RegistrationBody(UniqueEmail()));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("token").GetString()
            .Should().NotBeNullOrWhiteSpace();
    }

    [Fact]
    public async Task Register_WithExistingEmail_ReturnsConflictProblem()
    {
        using var client = CreateClientWithOwnIp();

        using var response = await client.PostAsJsonAsync("/api/account/register",
            RegistrationBody(TestUser.RegularUser.Email));

        await response.ShouldBeProblemAsync(HttpStatusCode.Conflict, "users.email-taken");
    }

    [Fact]
    public async Task Register_WithMismatchedPasswords_ReturnsValidationProblem()
    {
        using var client = CreateClientWithOwnIp();

        using var response = await client.PostAsJsonAsync("/api/account/register",
            RegistrationBody(UniqueEmail(), confirmPassword: "Different-Pa55word"));

        await response.ShouldBeProblemAsync(HttpStatusCode.BadRequest, "validation-failed");
    }

    [Fact]
    public async Task GetUserById_WithUnknownId_ReturnsNotFoundProblem()
    {
        using var client = await CreateAdminClientAsync();

        using var response = await client.GetAsync($"/api/users/{Guid.NewGuid()}");

        await response.ShouldBeProblemAsync(HttpStatusCode.NotFound, "not-found");
    }

    [Fact]
    public async Task UpdateUser_WithUnknownId_ReturnsNotFoundProblem()
    {
        using var client = await CreateAdminClientAsync();

        using var response = await client.PutAsJsonAsync($"/api/users/{Guid.NewGuid()}", new
        {
            firstName = "No",
            lastName = "Body",
            email = "no.body@example.com",
            userName = "nobody"
        });

        await response.ShouldBeProblemAsync(HttpStatusCode.NotFound, "not-found");
    }

    [Fact]
    public async Task UpdateUser_WithEmailOfAnotherAccount_ReturnsConflictAndLeavesBothAccountsUsable()
    {
        using var admin = await CreateAdminClientAsync();
        using var client = CreateClientWithOwnIp();
        var email = UniqueEmail();
        using var registered = await client.PostAsJsonAsync("/api/account/register", RegistrationBody(email));
        var user = await FindUserAsync(admin, email);
        object Body(string newEmail) => new
        {
            firstName = "Renamed",
            lastName = "Person",
            email = newEmail,
            userName = user.GetProperty("userName").GetString()
        };
        var url = $"/api/users/{user.GetProperty("id").GetString()}";

        using var taken = await admin.PutAsJsonAsync(url, Body(TestUser.RegularUser.Email.ToUpperInvariant()));
        using var own = await admin.PutAsJsonAsync(url, Body(email));
        using var signIn = await client.PostAsJsonAsync("/api/account/authenticate",
            new { email = TestUser.RegularUser.Email, password = TestUser.RegularUser.Password });

        await taken.ShouldBeProblemAsync(HttpStatusCode.Conflict, "users.email-taken");
        own.StatusCode.Should().Be(HttpStatusCode.OK);
        signIn.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task GetUser_AfterSigningIn_ReturnsTheTimesAsUtc()
    {
        using var admin = await CreateAdminClientAsync();
        using var client = CreateClientWithOwnIp();
        var email = UniqueEmail();
        using var registered = await client.PostAsJsonAsync("/api/account/register", RegistrationBody(email));
        var id = (await FindUserAsync(admin, email)).GetProperty("id").GetString();

        var user = await admin.GetFromJsonAsync<JsonElement>($"/api/users/{id}");

        user.GetProperty("lastActive").GetString().Should().EndWith("Z");
        user.GetProperty("created").GetString().Should().EndWith("Z");
    }

    [Theory]
    [InlineData("Administrator")]
    [InlineData("administrator")]
    public async Task RemoveRole_OfTheLastAdministrator_ReturnsConflictAndKeepsTheRole(string roleName)
    {
        using var admin = await CreateAdminClientAsync();
        var id = (await FindUserAsync(admin, TestUser.Administrator.Email)).GetProperty("id").GetString();

        using var response = await admin.DeleteAsync($"/api/users/{id}/roles/{roleName}");

        await response.ShouldBeProblemAsync(HttpStatusCode.Conflict, "users.last-administrator");
        Roles(await FindUserAsync(admin, TestUser.Administrator.Email)).Should().Contain("Administrator");
    }

    [Fact]
    public async Task RemoveRole_WhenAnotherAdministratorRemains_RemovesIt()
    {
        using var admin = await CreateAdminClientAsync();
        using var client = CreateClientWithOwnIp();
        var email = UniqueEmail();
        using var registered = await client.PostAsJsonAsync("/api/account/register", RegistrationBody(email));
        var id = (await FindUserAsync(admin, email)).GetProperty("id").GetString();
        using var assigned = await admin.PostAsJsonAsync($"/api/users/{id}/roles", new { roleName = "Administrator" });

        using var response = await admin.DeleteAsync($"/api/users/{id}/roles/Administrator");

        assigned.StatusCode.Should().Be(HttpStatusCode.OK);
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        Roles(await FindUserAsync(admin, email)).Should().Equal("User");
    }

    private static List<string?> Roles(JsonElement user) =>
        user.GetProperty("roles").EnumerateArray().Select(role => role.GetString()).ToList();

    private static async Task<JsonElement> FindUserAsync(HttpClient admin, string email)
    {
        var users = await admin.GetFromJsonAsync<JsonElement>("/api/users");
        return users.EnumerateArray().Single(user =>
            string.Equals(user.GetProperty("email").GetString(), email, StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task AssignRole_WithUnknownRole_ReturnsNotFoundProblem()
    {
        using var client = await CreateAdminClientAsync();
        var userId = await GetRegularUserIdAsync();

        using var response = await client.PostAsJsonAsync($"/api/users/{userId}/roles",
            new { roleName = "Astronaut" });

        await response.ShouldBeProblemAsync(HttpStatusCode.NotFound, "not-found");
    }

    [Fact]
    public async Task RemoveRole_WhenUserDoesNotHaveIt_ReturnsNotFoundProblemWithCode()
    {
        using var client = await CreateAdminClientAsync();
        var userId = await GetRegularUserIdAsync();

        using var response = await client.DeleteAsync($"/api/users/{userId}/roles/Moderator");

        await response.ShouldBeProblemAsync(HttpStatusCode.NotFound, "users.role-not-assigned");
    }

    [Fact]
    public async Task GetCurrentUser_WithUserToken_ReturnsProfile()
    {
        using var client = factory.CreateApiClient(await factory.GetAccessTokenAsync(TestUser.RegularUser));

        using var response = await client.GetAsync("/api/users/me");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("email").GetString()
            .Should().Be(TestUser.RegularUser.Email);
    }

    [Fact]
    public async Task GetAllUsers_AsAdmin_ReturnsRolesAndFavoriteCounts()
    {
        using var admin = await CreateAdminClientAsync();
        using var user = factory.CreateApiClient(await factory.GetAccessTokenAsync(TestUser.RegularUser));
        var paintings = await user.GetFromJsonAsync<JsonElement>("/api/paintings?pageIndex=1&pageSize=1");
        var paintingId = paintings.GetProperty("data")[0].GetProperty("id").GetGuid();
        using var added = await user.PostAsync($"/api/paintings/paintings/{paintingId}", content: null);

        var users = await admin.GetFromJsonAsync<JsonElement>("/api/users");

        using var removed = await user.DeleteAsync($"/api/paintings/paintings/{paintingId}");
        var regular = users.EnumerateArray()
            .Single(u => u.GetProperty("email").GetString() == TestUser.RegularUser.Email);
        regular.GetProperty("roles").EnumerateArray().Select(r => r.GetString()).Should().Contain("User");
        regular.GetProperty("favoritePaintingsCount").GetInt32().Should().BeGreaterThanOrEqualTo(1);
    }

    private async Task<HttpClient> CreateAdminClientAsync()
    {
        return factory.CreateApiClient(await factory.GetAccessTokenAsync(TestUser.Administrator));
    }

    private async Task<string> GetRegularUserIdAsync()
    {
        using var client = factory.CreateApiClient(await factory.GetAccessTokenAsync(TestUser.RegularUser));
        var profile = await client.GetFromJsonAsync<JsonElement>("/api/users/me");
        return profile.GetProperty("id").GetString()!;
    }

    // Registration is rate-limited per client IP; every test gets its own address.
    private HttpClient CreateClientWithOwnIp()
    {
        var client = factory.CreateApiClient();
        client.DefaultRequestHeaders.Add(TestClientIpStartupFilter.HeaderName,
            $"10.3.{Random.Shared.Next(0, 255)}.{Random.Shared.Next(1, 255)}");
        return client;
    }

    private static string UniqueEmail() => $"user-{Guid.NewGuid():N}@example.com";

    private static object RegistrationBody(string email, string password = "Valid-Pa55word",
        string? confirmPassword = null)
    {
        return new
        {
            firstName = "Integration",
            lastName = "User",
            email,
            password,
            confirmPassword = confirmPassword ?? password
        };
    }
}
