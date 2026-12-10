using ArtGallery.Application.Responses;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;

namespace ArtGallery.WebAPI.Errors;

/// <summary>
/// Builds ProblemDetails results for controllers. <see cref="From"/> maps a failed handler response:
/// the status comes from <see cref="BaseResponse.ErrorKind"/>, never from the message text.
/// </summary>
public static class ProblemResults
{
    private const string ValidationErrorsKey = "Validation";

    public static ProblemDetailsActionResult From(BaseResponse response)
    {
        var statusCode = response.ErrorKind switch
        {
            ErrorKind.Validation => StatusCodes.Status400BadRequest,
            ErrorKind.NotFound => StatusCodes.Status404NotFound,
            ErrorKind.Conflict => StatusCodes.Status409Conflict,
            ErrorKind.Unauthorized => StatusCodes.Status401Unauthorized,
            ErrorKind.BadRequest => StatusCodes.Status400BadRequest,
            _ => StatusCodes.Status400BadRequest
        };

        ProblemDetails problem = response.ValidationErrors is { Count: > 0 } errors
            ? new HttpValidationProblemDetails(new Dictionary<string, string[]>
            {
                [ValidationErrorsKey] = [.. errors]
            })
            : new ProblemDetails();

        problem.Status = statusCode;
        problem.Title = response.ErrorKind == ErrorKind.Validation
            ? "One or more validation errors occurred."
            : ReasonPhrases.GetReasonPhrase(statusCode);
        problem.Detail = string.IsNullOrWhiteSpace(response.Message) ? null : response.Message;
        problem.Extensions[ProblemCodes.ExtensionName] = response.Code ?? ProblemCodes.ForStatus(statusCode);

        return new ProblemDetailsActionResult(problem);
    }

    public static ProblemDetailsActionResult NotFound(string detail)
    {
        return Create(StatusCodes.Status404NotFound, detail);
    }

    public static ProblemDetailsActionResult BadRequest(string detail)
    {
        return Create(StatusCodes.Status400BadRequest, detail);
    }

    private static ProblemDetailsActionResult Create(int statusCode, string detail)
    {
        var problem = new ProblemDetails
        {
            Status = statusCode,
            Title = ReasonPhrases.GetReasonPhrase(statusCode),
            Detail = detail
        };
        problem.Extensions[ProblemCodes.ExtensionName] = ProblemCodes.ForStatus(statusCode);
        return new ProblemDetailsActionResult(problem);
    }
}
