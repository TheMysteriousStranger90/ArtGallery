using ArtGallery.ClientApp.Shared;
using FluentAssertions;

namespace ArtGallery.ClientApp.Tests;

public sealed class ProseTextTests
{
    [Fact]
    public void SplitParagraphs_BreaksOnLinesAndSkipsBlankOnes()
    {
        ProseText.SplitParagraphs("First line.\r\n\r\n  Second line. \nThird").Should()
            .Equal("First line.", "Second line.", "Third");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("  \n ")]
    public void SplitParagraphs_WithoutText_ReturnsNothing(string? text)
    {
        ProseText.SplitParagraphs(text).Should().BeEmpty();
    }
}
