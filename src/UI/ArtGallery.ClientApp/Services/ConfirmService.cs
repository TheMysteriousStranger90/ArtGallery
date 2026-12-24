namespace ArtGallery.ClientApp.Services;

/// <summary>Asks the user to confirm an action; <c>Shared/ConfirmDialog</c> shows the question.</summary>
public sealed class ConfirmService
{
    private TaskCompletionSource<bool>? _pending;

    public ConfirmRequest? Current { get; private set; }
    public event Action? OnChange;

    public Task<bool> ConfirmAsync(ConfirmRequest request)
    {
        // Only one dialog can be open: a new question counts as "no" to the previous one.
        _pending?.TrySetResult(false);

        _pending = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        Current = request;
        OnChange?.Invoke();
        return _pending.Task;
    }

    public void Answer(bool confirmed)
    {
        var pending = _pending;
        _pending = null;
        Current = null;
        OnChange?.Invoke();
        pending?.TrySetResult(confirmed);
    }
}
