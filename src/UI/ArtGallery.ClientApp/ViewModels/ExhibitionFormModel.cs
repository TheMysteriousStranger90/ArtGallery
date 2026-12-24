using System.ComponentModel.DataAnnotations;
using ArtGallery.ClientApp.Services;

namespace ArtGallery.ClientApp.ViewModels;

public sealed class ExhibitionFormModel : IValidatableObject
{
    [Required(ErrorMessage = "Enter a title.")]
    [StringLength(200, ErrorMessage = "Use at most 200 characters.")]
    public string? Title { get; set; }

    [Required(ErrorMessage = "Enter a description.")]
    [StringLength(2000, ErrorMessage = "Use at most 2000 characters.")]
    public string? Description { get; set; }

    [Required(ErrorMessage = "Choose the first day.")]
    public DateTime? StartDate { get; set; }

    [Required(ErrorMessage = "Choose the last day.")]
    public DateTime? EndDate { get; set; }

    public Guid? MuseumId { get; set; }

    [StringLength(500, ErrorMessage = "Use at most 500 characters.")]
    public string? ExternalVenueAddress { get; set; }

    public HashSet<Guid> PaintingIds { get; init; } = [];

    public static ExhibitionFormModel From(ExhibitionDetailDto exhibition) => new()
    {
        Title = exhibition.Title,
        Description = exhibition.Description,
        StartDate = exhibition.StartDate.Date,
        EndDate = exhibition.EndDate.Date,
        MuseumId = exhibition.Museum?.Id,
        ExternalVenueAddress = exhibition.ExternalVenueAddress,
        PaintingIds = exhibition.Paintings.Select(painting => painting.PaintingId).ToHashSet()
    };

    public CreateExhibitionCommand ToCreateCommand() => new()
    {
        Title = Title,
        Description = Description,
        StartDate = AsUtcDay(StartDate),
        EndDate = AsUtcDay(EndDate),
        MuseumId = MuseumId,
        ExternalVenueAddress = ExternalVenueAddress,
        PaintingIds = [.. PaintingIds]
    };

    public UpdateExhibitionCommand ToUpdateCommand(Guid id) => new()
    {
        Id = id,
        Title = Title,
        Description = Description,
        StartDate = AsUtcDay(StartDate),
        EndDate = AsUtcDay(EndDate),
        MuseumId = MuseumId,
        ExternalVenueAddress = ExternalVenueAddress,
        PaintingIds = [.. PaintingIds]
    };

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (EndDate < StartDate)
        {
            yield return new ValidationResult("The exhibition cannot end before it starts.", [nameof(EndDate)]);
        }

        if (MuseumId is null && string.IsNullOrWhiteSpace(ExternalVenueAddress))
        {
            yield return new ValidationResult("Choose a museum or enter the address of another venue.",
                [nameof(MuseumId)]);
        }
    }

    // Without the browser's offset: with it, the server would move the date to its own zone.
    private static DateTimeOffset AsUtcDay(DateTime? day) => new(day.GetValueOrDefault().Date, TimeSpan.Zero);
}
