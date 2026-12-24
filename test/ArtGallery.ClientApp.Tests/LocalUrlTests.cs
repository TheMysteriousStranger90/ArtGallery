using ArtGallery.ClientApp.Services;
using FluentAssertions;

namespace ArtGallery.ClientApp.Tests;

public sealed class LocalUrlTests
{
    [Theory]
    [InlineData("/gallery?artist=1", "/gallery?artist=1")]
    [InlineData("/", "/")]
    [InlineData(null, "/")]
    [InlineData("", "/")]
    [InlineData("https://evil.example/login", "/")]
    [InlineData("//evil.example", "/")]
    [InlineData("/\\evil.example", "/")]
    [InlineData("javascript:alert(1)", "/")]
    [InlineData("/login?returnUrl=%2F", "/")]
    [InlineData("/logout", "/")]
    public void OrHome_KeepsOnlyPagesOfThisSite(string? url, string expected)
    {
        LocalUrl.OrHome(url).Should().Be(expected);
    }
}
