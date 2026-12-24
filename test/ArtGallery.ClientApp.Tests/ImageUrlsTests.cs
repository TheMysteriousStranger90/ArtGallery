using ArtGallery.ClientApp.Services;
using FluentAssertions;

namespace ArtGallery.ClientApp.Tests;

public sealed class ImageUrlsTests
{
    private const string Wikimedia = "https://upload.wikimedia.org/wikipedia/commons";

    [Theory]
    [InlineData($"{Wikimedia}/9/9f/Vrubel_Demon.jpg", $"{Wikimedia}/thumb/9/9f/Vrubel_Demon.jpg/960px-Vrubel_Demon.jpg")]
    [InlineData($"{Wikimedia}/thumb/3/3c/P.jpg/1280px-P.jpg", $"{Wikimedia}/thumb/3/3c/P.jpg/960px-P.jpg")]
    [InlineData("https://res.cloudinary.com/demo/image/upload/v1/ArtGallery/a.jpg",
        "https://res.cloudinary.com/demo/image/upload/c_limit,w_960,q_auto,f_auto/v1/ArtGallery/a.jpg")]
    public void ForWidth_KnownHost_AsksForASmallerImage(string url, string expected)
    {
        ImageUrls.ForWidth(url, 960).Should().Be(expected);
    }

    [Theory]
    [InlineData($"{Wikimedia}/thumb/d/d4/B.jpg/500px-B.jpg")] // already smaller: never scale up
    [InlineData($"{Wikimedia}/a/a1/Drawing.svg")]
    [InlineData("https://example.com/picture.jpg")]
    [InlineData("not a url")]
    public void ForWidth_OtherImages_StayAsTheyAre(string url)
    {
        ImageUrls.ForWidth(url, 960).Should().Be(url);
    }

    [Fact]
    public void SourceSet_ListsEachDifferentSizeOnce()
    {
        ImageUrls.SourceSet($"{Wikimedia}/9/9f/D.jpg", [500, 960]).Should().Be(
            $"{Wikimedia}/thumb/9/9f/D.jpg/500px-D.jpg 500w, {Wikimedia}/thumb/9/9f/D.jpg/960px-D.jpg 960w");
        ImageUrls.SourceSet("https://example.com/picture.jpg", [500, 960]).Should().BeNull();
    }
}
