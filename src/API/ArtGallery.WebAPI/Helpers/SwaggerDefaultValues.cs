using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Mvc.ApiExplorer;
using Microsoft.OpenApi;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace ArtGallery.WebAPI.Helpers;

/// <summary>
/// Applies API Explorer metadata that Swashbuckle does not map on its own: the deprecated flag of the
/// API version, parameter descriptions, default values and required flags, and it removes response
/// media types the action does not produce.
/// </summary>
public class SwaggerDefaultValues : IOperationFilter
{
    public void Apply(OpenApiOperation operation, OperationFilterContext context)
    {
        var apiDescription = context.ApiDescription;

        operation.Deprecated |= apiDescription.IsDeprecated;

        if (operation.Responses is not null)
        {
            foreach (var responseType in apiDescription.SupportedResponseTypes)
            {
                var responseKey = responseType.IsDefaultResponse
                    ? "default"
                    : responseType.StatusCode.ToString(CultureInfo.InvariantCulture);

                if (!operation.Responses.TryGetValue(responseKey, out var response) || response.Content is null)
                {
                    continue;
                }

                foreach (var contentType in response.Content.Keys.ToList())
                {
                    if (!responseType.ApiResponseFormats.Any(format => format.MediaType == contentType))
                    {
                        response.Content.Remove(contentType);
                    }
                }
            }
        }

        if (operation.Parameters is null)
        {
            return;
        }

        // Parameters are exposed as IOpenApiParameter; only the concrete type is mutable.
        foreach (var parameter in operation.Parameters.OfType<OpenApiParameter>())
        {
            var description = apiDescription.ParameterDescriptions.First(p => p.Name == parameter.Name);

            parameter.Description ??= description.ModelMetadata?.Description;

            if (parameter.Schema is OpenApiSchema { Default: null } schema
                && description.DefaultValue is not null and not DBNull
                && description.ModelMetadata is not null)
            {
                var json = JsonSerializer.Serialize(description.DefaultValue, description.ModelMetadata.ModelType);
                schema.Default = JsonNode.Parse(json);
            }

            parameter.Required |= description.IsRequired;
        }
    }
}
