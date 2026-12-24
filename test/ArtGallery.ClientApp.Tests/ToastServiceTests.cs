using ArtGallery.ClientApp.Services;
using FluentAssertions;
using Microsoft.Extensions.Time.Testing;

namespace ArtGallery.ClientApp.Tests;

public sealed class ToastServiceTests
{
    private readonly FakeTimeProvider _clock = new();

    [Fact]
    public void Success_AfterItsDisplayTime_IsDismissed()
    {
        var toasts = new ToastService(_clock);
        toasts.Success("Saved.");

        _clock.Advance(ToastService.DisplayTime);

        toasts.Messages.Should().BeEmpty();
    }

    [Fact]
    public void Error_StaysUntilItIsDismissed()
    {
        var toasts = new ToastService(_clock);
        toasts.Error("Could not save.");

        _clock.Advance(TimeSpan.FromHours(1));

        var error = toasts.Messages.Should().ContainSingle().Subject;
        toasts.Dismiss(error.Id);
        toasts.Messages.Should().BeEmpty();
    }

    [Fact]
    public void Dismiss_NotifiesSubscribersOnce()
    {
        var toasts = new ToastService(_clock);
        toasts.Success("Saved.");
        var id = toasts.Messages[0].Id;
        var notifications = 0;
        toasts.OnChange += () => notifications++;

        toasts.Dismiss(id);
        _clock.Advance(ToastService.DisplayTime);

        notifications.Should().Be(1);
    }
}
