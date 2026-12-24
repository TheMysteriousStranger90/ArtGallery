using System.Text.Json.Serialization;

namespace ArtGallery.Application.Models;

/// <summary>The kinds of records that are kept after they are deleted. JSON and routes use the names.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<TrashType>))]
public enum TrashType
{
    Artist,
    Painting,
    Exhibition,
    Tag
}
