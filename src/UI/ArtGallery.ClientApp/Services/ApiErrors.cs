namespace ArtGallery.ClientApp.Services;

public static class ApiErrors
{
    /// <summary>
    /// Turns an API failure into a message for the user: the validation messages or the problem detail
    /// when the API sent them, otherwise an explanation of the status code. Never the raw response.
    /// </summary>
    public static string Describe(ApiException exception)
    {
        var problemText = exception switch
        {
            ApiException<HttpValidationProblemDetails> { Result: { } problem } =>
                problem.Errors is { Count: > 0 } errors
                    ? string.Join(' ', errors.Values.SelectMany(messages => messages))
                    : problem.Detail,
            ApiException<ProblemDetails> { Result: { } problem } => problem.Detail,
            _ => null
        };

        if (!string.IsNullOrWhiteSpace(problemText))
        {
            return problemText;
        }

        return exception.StatusCode switch
        {
            401 => "Your session has ended. Sign in again.",
            403 => "Your account does not have permission to do this.",
            404 => "This record no longer exists.",
            429 => "Too many attempts. Wait a minute and try again.",
            _ => "The server could not complete the request. Try again in a moment."
        };
    }
}
