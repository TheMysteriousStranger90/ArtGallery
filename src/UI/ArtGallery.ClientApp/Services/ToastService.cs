namespace ArtGallery.ClientApp.Services;

/// <summary>Short messages about finished actions. Errors stay until the user closes them.</summary>
public sealed class ToastService(TimeProvider timeProvider)
{
    public static readonly TimeSpan DisplayTime = TimeSpan.FromSeconds(6);

    private readonly List<ToastMessage> _messages = [];
    private readonly Dictionary<Guid, ITimer> _timers = [];

    public IReadOnlyList<ToastMessage> Messages => _messages;
    public event Action? OnChange;

    public void Success(string message) => Show(message, ToastLevel.Success);
    public void Error(string message) => Show(message, ToastLevel.Error);
    public void Warning(string message) => Show(message, ToastLevel.Warning);

    public void Show(string message, ToastLevel level = ToastLevel.Info)
    {
        var toast = new ToastMessage(message, level, Guid.NewGuid());
        _messages.Add(toast);

        if (level != ToastLevel.Error)
        {
            _timers[toast.Id] = timeProvider.CreateTimer(_ => Dismiss(toast.Id), null, DisplayTime,
                Timeout.InfiniteTimeSpan);
        }

        OnChange?.Invoke();
    }

    public void Dismiss(Guid id)
    {
        if (_timers.Remove(id, out var timer))
        {
            timer.Dispose();
        }

        if (_messages.RemoveAll(m => m.Id == id) > 0)
        {
            OnChange?.Invoke();
        }
    }
}
