using Microsoft.OpenApi;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace ArtGallery.WebAPI.Helpers;

/// <summary>
/// Marks the optional fields of multipart forms as nullable. Swashbuckle leaves that out, and the NSwag
/// client then throws <see cref="ArgumentNullException"/> for a field the API does not need, such as
/// the image when a painting is edited.
/// </summary>
public sealed class NullableFormFieldsFilter : IOperationFilter
{
    private const string MultipartFormData = "multipart/form-data";

    public void Apply(OpenApiOperation operation, OperationFilterContext context)
    {
        if (operation.RequestBody?.Content is not { } content
            || !content.TryGetValue(MultipartFormData, out var form)
            || form.Schema?.Properties is not { } fields)
        {
            return;
        }

        foreach (var parameter in context.ApiDescription.ParameterDescriptions)
        {
            if (parameter.ModelMetadata is { IsRequired: false }
                && fields.TryGetValue(parameter.Name, out var field)
                && field is OpenApiSchema schema)
            {
                schema.Type |= JsonSchemaType.Null;
            }
        }
    }
}
