using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using HttpJsonOptions = Microsoft.AspNetCore.Http.Json.JsonOptions;

namespace ArtGallery.WebAPI.Errors;

/// <summary>
/// Writes a ProblemDetails body as <c>application/problem+json</c>, serialized by its runtime type so
/// derived shapes keep their members (for example <c>errors</c> of a validation problem), and with the
/// shared <c>traceId</c> / <c>code</c> extensions from <see cref="ProblemDetailsOptions"/>.
/// Unlike an <see cref="ObjectResult"/>, it is not rewritten by <c>[Produces("application/json")]</c>.
/// It derives from <see cref="ActionResult"/> so actions declared as <c>ActionResult&lt;T&gt;</c> can return it.
/// </summary>
public sealed class ProblemDetailsActionResult(ProblemDetails problem) : ActionResult
{
    public const string ContentType = "application/problem+json";

    public ProblemDetails Problem { get; } = problem;

    public override async Task ExecuteResultAsync(ActionContext context)
    {
        var httpContext = context.HttpContext;
        var services = httpContext.RequestServices;
        httpContext.Response.StatusCode = Problem.Status ?? StatusCodes.Status500InternalServerError;

        services.GetRequiredService<IOptions<ProblemDetailsOptions>>().Value.CustomizeProblemDetails?.Invoke(
            new ProblemDetailsContext { HttpContext = httpContext, ProblemDetails = Problem });

        var serializerOptions = services.GetRequiredService<IOptions<HttpJsonOptions>>().Value.SerializerOptions;

        await httpContext.Response.WriteAsJsonAsync(Problem, Problem.GetType(), serializerOptions, ContentType,
            httpContext.RequestAborted);
    }
}
