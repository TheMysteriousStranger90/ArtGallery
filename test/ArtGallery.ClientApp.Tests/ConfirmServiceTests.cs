using ArtGallery.ClientApp.Services;
using FluentAssertions;

namespace ArtGallery.ClientApp.Tests;

public sealed class ConfirmServiceTests
{
    private static readonly ConfirmRequest Request = new("Delete?", "It moves to the trash.", "Delete");

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ConfirmAsync_ReturnsTheAnswer(bool answer)
    {
        var service = new ConfirmService();
        var pending = service.ConfirmAsync(Request);
        service.Current.Should().Be(Request);

        service.Answer(answer);

        (await pending).Should().Be(answer);
        service.Current.Should().BeNull();
    }

    [Fact]
    public async Task ConfirmAsync_WhileAnotherIsOpen_DeclinesTheFirst()
    {
        var service = new ConfirmService();
        var first = service.ConfirmAsync(Request);

        var second = service.ConfirmAsync(Request with { Title = "Second?" });

        (await first).Should().BeFalse();
        second.IsCompleted.Should().BeFalse();
        service.Current!.Title.Should().Be("Second?");
    }
}
