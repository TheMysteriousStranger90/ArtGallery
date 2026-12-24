namespace ArtGallery.Application.Responses;

/// <summary>
/// Stable error codes that handlers put into <see cref="BaseResponse.Code"/>. General codes are plain
/// kebab-case; business rules use <c>&lt;area&gt;.&lt;reason&gt;</c>.
/// </summary>
public static class ErrorCodes
{
    public const string ValidationFailed = "validation-failed";
    public const string NotFound = "not-found";
    public const string Conflict = "conflict";
    public const string Unauthorized = "unauthorized";

    public const string TagNameTaken = "tags.name-taken";
    public const string TrashArtistDeleted = "trash.artist-deleted";
    public const string ImageUploadFailed = "images.upload-failed";
    public const string PaintingNotInExhibition = "exhibitions.painting-not-in-exhibition";
    public const string EmailTaken = "users.email-taken";
    public const string RegistrationFailed = "users.registration-failed";
    public const string RoleNotAssigned = "users.role-not-assigned";
    public const string LastAdministrator = "users.last-administrator";
}
