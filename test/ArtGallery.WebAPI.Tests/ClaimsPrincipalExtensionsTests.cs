using System.Security.Claims;
using ArtGallery.WebAPI.Extensions;
using FluentAssertions;

namespace ArtGallery.WebAPI.Tests;

public sealed class ClaimsPrincipalExtensionsTests
{
    [Fact]
    public void GetUserId_WithNameIdentifierAndUidClaims_ReturnsNameIdentifier()
    {
        var user = CreateUser(
            new Claim(ClaimTypes.NameIdentifier, "name-identifier-id"),
            new Claim(ClaimsPrincipalExtensions.UserIdClaimType, "uid-id"));

        var userId = user.GetUserId();

        userId.Should().Be("name-identifier-id");
    }

    [Fact]
    public void GetUserId_WithOnlyUidClaim_ReturnsUid()
    {
        var user = CreateUser(new Claim(ClaimsPrincipalExtensions.UserIdClaimType, "uid-id"));

        var userId = user.GetUserId();

        userId.Should().Be("uid-id");
    }

    [Fact]
    public void GetUserId_WithoutIdClaims_ReturnsNull()
    {
        var user = CreateUser(new Claim(ClaimTypes.Email, "someone@example.com"));

        var userId = user.GetUserId();

        userId.Should().BeNull();
    }

    [Fact]
    public void GetUserId_WithNullPrincipal_ReturnsNull()
    {
        ClaimsPrincipal? user = null;

        var userId = user.GetUserId();

        userId.Should().BeNull();
    }

    private static ClaimsPrincipal CreateUser(params Claim[] claims)
    {
        return new ClaimsPrincipal(new ClaimsIdentity(claims, authenticationType: "Test"));
    }
}
