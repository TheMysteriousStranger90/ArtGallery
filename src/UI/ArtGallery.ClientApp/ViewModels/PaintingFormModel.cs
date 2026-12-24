using System.ComponentModel.DataAnnotations;
using ArtGallery.ClientApp.Services;

namespace ArtGallery.ClientApp.ViewModels;

public sealed class PaintingFormModel : IValidatableObject
{
    [Required(ErrorMessage = "Enter a title.")]
    [StringLength(200, ErrorMessage = "Use at most 200 characters.")]
    public string? Title { get; set; }

    [Required(ErrorMessage = "Enter a description.")]
    [StringLength(2000, ErrorMessage = "Use at most 2000 characters.")]
    public string? Description { get; set; }

    [Required(ErrorMessage = "Enter the year.")]
    [Range(1, 9999, ErrorMessage = "Enter a year such as 1850.")]
    public int? CreationYear { get; set; }

    [Required(ErrorMessage = "Enter the medium, such as oil on canvas.")]
    [StringLength(100, ErrorMessage = "Use at most 100 characters.")]
    public string? Medium { get; set; }

    [StringLength(100, ErrorMessage = "Use at most 100 characters.")]
    public string? Dimensions { get; set; }

    [Required(ErrorMessage = "Choose the type of paint.")]
    public PaintType? PaintType { get; set; }

    [Required(ErrorMessage = "Choose an artist.")]
    public Guid? ArtistId { get; set; }

    public Guid? GenreId { get; set; }

    public Guid? MuseumId { get; set; }

    public HashSet<Guid> TagIds { get; init; } = [];

    public static PaintingFormModel From(PaintingDetailDto painting) => new()
    {
        Title = painting.Title,
        Description = painting.Description,
        CreationYear = painting.CreationYear,
        Medium = painting.Medium,
        Dimensions = painting.Dimensions,
        PaintType = painting.PaintType,
        ArtistId = painting.Artist?.Id,
        GenreId = painting.Genre?.Id,
        MuseumId = painting.Museum?.Id,
        TagIds = painting.Tags.Select(tag => tag.TagId).ToHashSet()
    };

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        var clock = (TimeProvider?)validationContext.GetService(typeof(TimeProvider)) ?? TimeProvider.System;
        if (CreationYear > clock.GetUtcNow().Year)
        {
            yield return new ValidationResult("The year cannot be in the future.", [nameof(CreationYear)]);
        }
    }
}
