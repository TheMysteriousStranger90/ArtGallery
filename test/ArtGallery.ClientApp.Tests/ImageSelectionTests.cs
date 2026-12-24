using ArtGallery.ClientApp.ViewModels;
using FluentAssertions;

namespace ArtGallery.ClientApp.Tests;

public sealed class ImageSelectionTests
{
    private const long MaxBytes = 5 * 1024 * 1024;
    private static readonly SelectedImage NewImage = new("new.png", "image/png", [1, 2, 3]);

    [Fact]
    public void Untouched_KeepsTheCurrentImage()
    {
        var selection = new ImageSelection("https://images.test/old.jpg");

        selection.KeepExisting.Should().BeTrue();
        selection.PreviewUrl.Should().Be("https://images.test/old.jpg");
        selection.ToFileParameter().Should().BeNull();
    }

    [Fact]
    public void Select_ShowsAndSendsTheNewImage()
    {
        var selection = new ImageSelection("https://images.test/old.jpg");

        selection.Select(NewImage);

        selection.KeepExisting.Should().BeFalse();
        selection.PreviewUrl.Should().Be("data:image/png;base64,AQID");
        var file = selection.ToFileParameter()!;
        file.FileName.Should().Be("new.png");
        file.ContentType.Should().Be("image/png");
        file.Data.Length.Should().Be(3);
    }

    [Fact]
    public void Remove_LeavesNoImage()
    {
        var selection = new ImageSelection("https://images.test/old.jpg");

        selection.Remove();

        selection.KeepExisting.Should().BeFalse();
        selection.PreviewUrl.Should().BeNull();
        selection.ToFileParameter().Should().BeNull();
    }

    [Fact]
    public void Undo_RestoresTheCurrentImage()
    {
        var selection = new ImageSelection("https://images.test/old.jpg");
        selection.Remove();
        selection.Select(NewImage);

        selection.Undo();

        selection.KeepExisting.Should().BeTrue();
        selection.HasChanges.Should().BeFalse();
        selection.PreviewUrl.Should().Be("https://images.test/old.jpg");
    }

    [Theory]
    [InlineData("image/jpeg", MaxBytes, null)]
    [InlineData("image/webp", 1, null)]
    [InlineData("image/png", MaxBytes + 1, "This image is larger than 5 MB. Choose a smaller file.")]
    [InlineData("image/svg+xml", 10, "Choose a JPEG, PNG, WebP or GIF image.")]
    [InlineData("application/pdf", 10, "Choose a JPEG, PNG, WebP or GIF image.")]
    [InlineData("image/png", 0, "This file is empty. Choose another image.")]
    public void Validate_ChecksTypeAndSize(string contentType, long size, string? expected)
    {
        ImageSelection.Validate(contentType, size, MaxBytes).Should().Be(expected);
    }
}
