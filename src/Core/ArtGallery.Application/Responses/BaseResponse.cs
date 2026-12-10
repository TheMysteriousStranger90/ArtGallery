namespace ArtGallery.Application.Responses;

public class BaseResponse
{
    public BaseResponse()
    {
        Success = true;
    }

    public BaseResponse(string message)
    {
        Success = true;
        Message = message;
    }

    public BaseResponse(string message, bool success)
    {
        Success = success;
        Message = message;
    }

    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public List<string>? ValidationErrors { get; set; }

    /// <summary>Kind of expected failure; <see cref="Responses.ErrorKind.None"/> on success.</summary>
    public ErrorKind ErrorKind { get; set; }

    /// <summary>Stable, kebab-case error code for clients (for example <c>not-found</c>).</summary>
    public string? Code { get; set; }
}
