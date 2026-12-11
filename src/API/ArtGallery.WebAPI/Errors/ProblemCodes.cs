namespace ArtGallery.WebAPI.Errors;

/// <summary>
/// Stable, kebab-case values of the ProblemDetails <c>code</c> extension. Clients switch on these;
/// the human-readable title and detail may change.
/// </summary>
public static class ProblemCodes
{
    public const string ExtensionName = "code";

    public const string BadRequest = "bad-request";
    public const string ValidationFailed = "validation-failed";
    public const string Unauthorized = "unauthorized";
    public const string Forbidden = "forbidden";
    public const string NotFound = "not-found";
    public const string MethodNotAllowed = "method-not-allowed";
    public const string Conflict = "conflict";
    public const string UnsupportedMediaType = "unsupported-media-type";
    public const string TooManyRequests = "too-many-requests";
    public const string InternalError = "internal-error";

    /// <summary>The general code for an HTTP status, used when nothing more specific is known.</summary>
    public static string ForStatus(int statusCode)
    {
        return statusCode switch
        {
            StatusCodes.Status400BadRequest => BadRequest,
            StatusCodes.Status401Unauthorized => Unauthorized,
            StatusCodes.Status403Forbidden => Forbidden,
            StatusCodes.Status404NotFound => NotFound,
            StatusCodes.Status405MethodNotAllowed => MethodNotAllowed,
            StatusCodes.Status409Conflict => Conflict,
            StatusCodes.Status415UnsupportedMediaType => UnsupportedMediaType,
            StatusCodes.Status429TooManyRequests => TooManyRequests,
            >= 500 => InternalError,
            _ => $"http-{statusCode}"
        };
    }
}
