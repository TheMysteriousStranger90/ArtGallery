namespace ArtGallery.ClientApp.Services;

/// <summary>Names of the generated <see cref="PaintType"/> values, in the order of the API's enum.</summary>
public static class PaintTypes
{
    public static readonly IReadOnlyList<(PaintType Value, string Name)> All =
    [
        (PaintType._0, "Oil"),
        (PaintType._1, "Acrylic"),
        (PaintType._2, "Watercolor"),
        (PaintType._3, "Gouache"),
        (PaintType._4, "Tempera"),
        (PaintType._5, "Pastel"),
        (PaintType._6, "Encaustic"),
        (PaintType._7, "Fresco"),
        (PaintType._8, "Ink"),
        (PaintType._9, "Digital"),
        (PaintType._10, "Mixed media"),
        (PaintType._11, "Other")
    ];
}
