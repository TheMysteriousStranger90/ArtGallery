namespace ArtGallery.WebAPI.Errors;

/// <summary>
/// Posts an alert about an unexpected error to the webhook in <c>Monitoring:AlertWebhook</c>.
/// Without a webhook it does nothing.
/// </summary>
public sealed class ErrorNotifier(
    IConfiguration configuration,
    IHttpClientFactory httpClientFactory,
    TimeProvider timeProvider,
    ILogger<ErrorNotifier> logger) : IErrorNotifier
{
    public const string HttpClientName = "error-alerts";

    private readonly string? _webhookUrl = configuration["Monitoring:AlertWebhook"];

    public async Task NotifyErrorAsync(Exception exception, string context, object? additionalData = null)
    {
        if (string.IsNullOrEmpty(_webhookUrl))
        {
            logger.LogDebug("No alert webhook configured; skipping the alert for {Context}", context);
            return;
        }

        var alert = new
        {
            Application = "ArtGalleryAPI",
            Context = context,
            ErrorMessage = exception.Message,
            exception.StackTrace,
            AdditionalData = additionalData,
            Timestamp = timeProvider.GetUtcNow()
        };

        try
        {
            using var response = await httpClientFactory.CreateClient(HttpClientName)
                .PostAsJsonAsync(_webhookUrl, alert);
            response.EnsureSuccessStatusCode();

            logger.LogInformation("Error alert sent for {Context}", context);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            // An alert that cannot be delivered must not fail the request that triggered it.
            logger.LogError(ex, "Failed to send the error alert for {Context}", context);
        }
    }
}
