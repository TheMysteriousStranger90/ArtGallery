using System.Net.Http.Headers;
using System.Net.Http.Json;
using ArtGallery.Application.Contracts.Infrastructure;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Testcontainers.MsSql;

namespace ArtGallery.IntegrationTests.Infrastructure;

/// <summary>
/// Hosts the real API in memory against a throw-away SQL Server container.
/// One instance is shared by every test in <see cref="ApiCollectionDefinition"/>: startup runs the EF migrations
/// and the seeders of both databases once.
/// </summary>
public sealed class ArtGalleryApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    public const string EnvironmentName = "Testing";

    private const string SqlServerImage = "mcr.microsoft.com/mssql/server:2022-latest";

    // Test-only signing key: it exists solely in this process and never leaves the test run.
    public const string JwtSigningKey = "artgallery-integration-tests-signing-key-0123456789-abcdefghijklmnop";
    public const string JwtIssuer = "ArtGallery.IntegrationTests";
    public const string JwtAudience = "ArtGallery.IntegrationTests";

    /// <summary>The only origin the test host allows through CORS.</summary>
    public const string AllowedCorsOrigin = "https://client.test";

    private readonly MsSqlContainer _sqlContainer = new MsSqlBuilder(SqlServerImage).Build();

    private readonly Dictionary<string, string> _accessTokens = [];

    /// <summary>Replaces Microsoft Graph for the external-login tests.</summary>
    public FakeMicrosoftIdTokenValidator MicrosoftSignIn { get; } = new();

    /// <summary>Replaces Cloudinary, so no test uploads anything.</summary>
    public FakeImageService Images { get; } = new();

    private readonly SemaphoreSlim _tokenLock = new(1, 1);

    public async Task InitializeAsync()
    {
        await _sqlContainer.StartAsync();
    }

    async Task IAsyncLifetime.DisposeAsync()
    {
        await DisposeAsync();
        await _sqlContainer.DisposeAsync();
        _tokenLock.Dispose();
    }

    /// <summary>
    /// Creates a client that talks HTTPS to the in-memory server, optionally with a bearer token.
    /// </summary>
    public HttpClient CreateApiClient(string? accessToken = null)
    {
        var client = CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
            AllowAutoRedirect = false
        });

        if (accessToken is not null)
        {
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        }

        return client;
    }

    /// <summary>
    /// Signs in through <c>POST /api/account/authenticate</c> once per user and caches the token,
    /// so the tests stay well below the authentication rate limit.
    /// </summary>
    public async Task<string> GetAccessTokenAsync(TestUser user)
    {
        await _tokenLock.WaitAsync();
        try
        {
            if (_accessTokens.TryGetValue(user.Email, out var cached))
            {
                return cached;
            }

            using var client = CreateApiClient();
            using var response = await client.PostAsJsonAsync(
                "/api/account/authenticate",
                new { email = user.Email, password = user.Password });

            response.EnsureSuccessStatusCode();

            var body = await response.Content.ReadFromJsonAsync<AuthenticationResult>();
            var token = body?.Token;

            if (string.IsNullOrEmpty(token))
            {
                throw new InvalidOperationException($"No token was returned for the seeded user {user.Email}.");
            }

            _accessTokens[user.Email] = token;
            return token;
        }
        finally
        {
            _tokenLock.Release();
        }
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment(EnvironmentName);

        // Program configures Serilog while it creates the builder, before ConfigureAppConfiguration
        // below applies: host settings are visible that early. No Elasticsearch sink in tests.
        builder.UseSetting("ELASTICSEARCH_URI", string.Empty);

        builder.ConfigureAppConfiguration((_, configuration) =>
        {
            configuration.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:ArtGalleryDbConnection"] = BuildConnectionString("ArtGalleryDB"),
                ["ConnectionStrings:ArtGalleryIdentityDbConnection"] = BuildConnectionString("ArtGalleryIdentityDB"),
                ["JwtSettings:Key"] = JwtSigningKey,
                ["JwtSettings:Issuer"] = JwtIssuer,
                ["JwtSettings:Audience"] = JwtAudience,
                ["JwtSettings:DurationInMinutes"] = "60",
                ["Seed:DemoUsers"] = "true",
                ["Cors:AllowedOrigins:0"] = AllowedCorsOrigin,
                ["ElasticsearchSettings:Uri"] = string.Empty,
                ["ELASTICSEARCH_URI"] = string.Empty,
                ["Monitoring:AlertWebhook"] = string.Empty,
                // Placeholder account: the Cloudinary client needs a cloud name to be constructed.
                // IImageService itself is replaced by FakeImageService, so nothing is sent to it.
                ["CloudinarySettings:CloudName"] = "integration-tests",
                ["CloudinarySettings:ApiKey"] = "integration-tests",
                ["CloudinarySettings:ApiSecret"] = "integration-tests"
            });
        });

        builder.ConfigureServices(services => services
            .AddSingleton<IStartupFilter, TestClientIpStartupFilter>()
            .AddSingleton<IStartupFilter, HostCultureStartupFilter>());

        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<IMicrosoftIdTokenValidator>();
            services.AddSingleton<IMicrosoftIdTokenValidator>(MicrosoftSignIn);
            services.RemoveAll<IImageService>();
            services.AddSingleton<IImageService>(Images);
        });
    }

    /// <summary>
    /// Connection string for <paramref name="database"/> on the shared SQL Server container.
    /// </summary>
    public string BuildConnectionString(string database)
    {
        var connectionString = new SqlConnectionStringBuilder(_sqlContainer.GetConnectionString())
        {
            InitialCatalog = database
        };

        return connectionString.ConnectionString;
    }

    private sealed record AuthenticationResult(string Token);
}
