using ArtGallery.Application.Exceptions;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace ArtGallery.WebAPI.Errors;

/// <summary>
/// The single place that turns exceptions into HTTP responses (RFC 9457 ProblemDetails).
/// <list type="bullet">
/// <item><see cref="CustomException"/> with a 4xx status keeps its status and its client-facing message.</item>
/// <item><see cref="BadHttpRequestException"/> (malformed request) keeps its 4xx status.</item>
/// <item>Anything else is a 500 without internal details outside Development, and triggers an alert.</item>
/// </list>
/// </summary>
public sealed class ApiExceptionHandler(
    IProblemDetailsService problemDetailsService,
    IErrorNotifier errorNotifier,
    IHostEnvironment environment,
    ILogger<ApiExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception,
        CancellationToken cancellationToken)
    {
        var request = httpContext.Request;
        var (statusCode, detail) = Describe(exception);

        if (statusCode >= StatusCodes.Status500InternalServerError)
        {
            logger.LogError(exception, "Unhandled exception for {Method} {Path}", request.Method, request.Path);

            await errorNotifier.NotifyErrorAsync(exception,
                $"Unhandled exception in request {request.Method} {request.Path}",
                new { RequestPath = request.Path.Value, RequestMethod = request.Method });
        }
        else
        {
            logger.LogInformation("Request {Method} {Path} failed with status {StatusCode}",
                request.Method, request.Path, statusCode);
        }

        httpContext.Response.StatusCode = statusCode;

        var problem = new ProblemDetails { Status = statusCode, Detail = detail };
        problem.Extensions[ProblemCodes.ExtensionName] = ProblemCodes.ForStatus(statusCode);

        if (exception is CustomException { ErrorMessages.Count: > 0 } customException
            && statusCode < StatusCodes.Status500InternalServerError)
        {
            problem.Extensions["errors"] = customException.ErrorMessages;
        }

        return await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails = problem,
            Exception = exception
        });
    }

    private (int StatusCode, string? Detail) Describe(Exception exception)
    {
        return exception switch
        {
            CustomException custom when (int)custom.StatusCode < StatusCodes.Status500InternalServerError
                => ((int)custom.StatusCode, custom.Message),
            BadHttpRequestException badRequest
                => (badRequest.StatusCode, "The request is malformed."),
            _ => (StatusCodes.Status500InternalServerError,
                environment.IsDevelopment() ? exception.Message : "An unexpected error occurred.")
        };
    }
}
