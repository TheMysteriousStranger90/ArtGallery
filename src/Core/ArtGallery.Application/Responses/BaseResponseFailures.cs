namespace ArtGallery.Application.Responses;

/// <summary>
/// Marks a response as an expected failure (validation, not found, conflict, unauthorized).
/// Handlers return these instead of throwing; controllers map <see cref="BaseResponse.ErrorKind"/>
/// to the HTTP status.
/// </summary>
public static class BaseResponseFailures
{
    public static TResponse ValidationFailed<TResponse>(this TResponse response, IEnumerable<string> errors)
        where TResponse : BaseResponse
    {
        response.ValidationErrors = errors.ToList();
        return response.Fail(ErrorKind.Validation, ErrorCodes.ValidationFailed,
            "One or more validation errors occurred.");
    }

    public static TResponse NotFound<TResponse>(this TResponse response, string message,
        string code = ErrorCodes.NotFound)
        where TResponse : BaseResponse
    {
        return response.Fail(ErrorKind.NotFound, code, message);
    }

    public static TResponse Conflict<TResponse>(this TResponse response, string code, string message)
        where TResponse : BaseResponse
    {
        return response.Fail(ErrorKind.Conflict, code, message);
    }

    public static TResponse BadRequest<TResponse>(this TResponse response, string code, string message)
        where TResponse : BaseResponse
    {
        return response.Fail(ErrorKind.BadRequest, code, message);
    }

    public static TResponse Unauthorized<TResponse>(this TResponse response, string message)
        where TResponse : BaseResponse
    {
        return response.Fail(ErrorKind.Unauthorized, ErrorCodes.Unauthorized, message);
    }

    private static TResponse Fail<TResponse>(this TResponse response, ErrorKind kind, string code, string message)
        where TResponse : BaseResponse
    {
        response.Success = false;
        response.ErrorKind = kind;
        response.Code = code;
        response.Message = message;
        return response;
    }
}
