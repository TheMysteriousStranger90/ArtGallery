namespace ArtGallery.Application.Responses;

/// <summary>
/// Category of an expected failure returned by a handler. Controllers choose the HTTP status from it;
/// they never parse <see cref="BaseResponse.Message"/>.
/// </summary>
public enum ErrorKind
{
    None = 0,
    Validation,
    NotFound,
    Conflict,
    Unauthorized,

    /// <summary>The request cannot be processed as sent (for example, an image the image host rejects).</summary>
    BadRequest
}
