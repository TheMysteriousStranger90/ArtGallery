using System.IdentityModel.Tokens.Jwt;
using ArtGallery.Application.Contracts.Identity;
using ArtGallery.Application.Helpers;
using ArtGallery.Identity.Services;
using ArtGallery.IntegrationTests.Infrastructure;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;

namespace ArtGallery.IntegrationTests;

[Collection(ApiCollectionDefinition.Name)]
public sealed class JwtTokenServiceTests(ArtGalleryApiFactory factory)
{
    private static readonly DateTimeOffset IssuedAt = new(2031, 3, 1, 9, 30, 0, TimeSpan.Zero);

    [Fact]
    public async Task CreateToken_ExpiresTheConfiguredDurationAfterIssue()
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var settings = scope.ServiceProvider.GetRequiredService<IOptions<JwtSettings>>().Value;

        var token = await CreateTokenForAsync(scope, TestUser.Administrator);

        token.ValidTo.Should().Be(IssuedAt.UtcDateTime.AddMinutes(settings.DurationInMinutes));
    }

    [Fact]
    public async Task CreateToken_CarriesTheUserIdAndRoles()
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var userManagerService = scope.ServiceProvider.GetRequiredService<IUserManagerService>();
        var admin = await userManagerService.UserManager.FindByEmailAsync(TestUser.Administrator.Email);

        var token = await CreateTokenForAsync(scope, TestUser.Administrator);

        token.Claims.Should().ContainSingle(c => c.Type == "uid").Which.Value.Should().Be(admin!.Id);
        token.Claims.Where(c => c.Type == "roles").Select(c => c.Value).Should().Contain("Administrator");
        token.Issuer.Should().Be(ArtGalleryApiFactory.JwtIssuer);
    }

    private static async Task<JwtSecurityToken> CreateTokenForAsync(AsyncServiceScope scope, TestUser testUser)
    {
        var services = scope.ServiceProvider;
        var userManagerService = services.GetRequiredService<IUserManagerService>();
        var service = new JwtTokenService(userManagerService,
            services.GetRequiredService<IOptions<JwtSettings>>(), new FakeTimeProvider(IssuedAt));
        var user = await userManagerService.UserManager.FindByEmailAsync(testUser.Email);

        var token = await service.CreateTokenAsync(user!);

        return new JwtSecurityTokenHandler().ReadJwtToken(token);
    }
}
