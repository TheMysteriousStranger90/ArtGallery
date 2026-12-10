using System.Diagnostics;
using ArtGallery.WebAPI.Errors;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Infrastructure;

namespace ArtGallery.WebAPI.Extensions;

public static class ProblemDetailsExtensions
{
    /// <summary>
    /// Every error response becomes RFC 9457 ProblemDetails with a <c>traceId</c> and a stable
    /// <c>code</c> extension: exceptions through <see cref="ApiExceptionHandler"/>, empty 4xx/5xx
    /// responses (401/403 challenges, 404, 405, 429) through <c>UseStatusCodePages</c>, and model
    /// validation errors through <c>[ApiController]</c>.
    /// </summary>
    public static IServiceCollection AddApiProblemDetails(this IServiceCollection services)
    {
        services.AddProblemDetails(options =>
        {
            options.CustomizeProblemDetails = context =>
            {
                var problem = context.ProblemDetails;
                var statusCode = problem.Status ?? context.HttpContext.Response.StatusCode;

                problem.Extensions.TryAdd("traceId",
                    Activity.Current?.Id ?? context.HttpContext.TraceIdentifier);

                problem.Extensions.TryAdd(ProblemCodes.ExtensionName,
                    problem is HttpValidationProblemDetails
                        ? ProblemCodes.ValidationFailed
                        : ProblemCodes.ForStatus(statusCode));
            };
        });

        services.AddExceptionHandler<ApiExceptionHandler>();

        // [ApiController] model-validation 400s: same writer as every other problem, so the
        // controllers' [Produces("application/json")] does not strip the problem+json content type.
        services.Configure<ApiBehaviorOptions>(options =>
        {
            options.InvalidModelStateResponseFactory = context =>
            {
                var mvcProblem = context.HttpContext.RequestServices
                    .GetRequiredService<ProblemDetailsFactory>()
                    .CreateValidationProblemDetails(context.HttpContext, context.ModelState);

                // IProblemDetailsService serializes HttpValidationProblemDetails with its "errors";
                // the MVC-specific ValidationProblemDetails would be written as a plain ProblemDetails.
                var problem = new HttpValidationProblemDetails(mvcProblem.Errors)
                {
                    Type = mvcProblem.Type,
                    Title = mvcProblem.Title,
                    Status = mvcProblem.Status,
                    Detail = mvcProblem.Detail,
                    Instance = mvcProblem.Instance
                };
                foreach (var (key, value) in mvcProblem.Extensions)
                {
                    problem.Extensions[key] = value;
                }

                return new ProblemDetailsActionResult(problem);
            };
        });

        return services;
    }
}
