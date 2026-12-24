using System.ComponentModel.DataAnnotations;
using ArtGallery.ClientApp.Services;

namespace ArtGallery.ClientApp.ViewModels;

public sealed class ArtistFormModel : IValidatableObject
{
    [Required(ErrorMessage = "Enter the first name.")]
    [StringLength(100, ErrorMessage = "Use at most 100 characters.")]
    public string? FirstName { get; set; }

    [Required(ErrorMessage = "Enter the last name.")]
    [StringLength(100, ErrorMessage = "Use at most 100 characters.")]
    public string? LastName { get; set; }

    public DateTimeOffset? BirthDate { get; set; }

    public DateTimeOffset? DeathDate { get; set; }

    [StringLength(50, ErrorMessage = "Use at most 50 characters.")]
    public string? Nationality { get; set; }

    [StringLength(500, ErrorMessage = "Use at most 500 characters.")]
    public string? BiographyShortDescription { get; set; }

    public string? BiographyContent { get; set; }

    [StringLength(3000, ErrorMessage = "Use at most 3000 characters.")]
    public string? BiographyReferences { get; set; }

    public static ArtistFormModel From(ArtistDetailDto artist) => new()
    {
        FirstName = artist.FirstName,
        LastName = artist.LastName,
        BirthDate = artist.BirthDate,
        DeathDate = artist.DeathDate,
        Nationality = artist.Nationality,
        BiographyShortDescription = artist.Biography?.ShortDescription,
        BiographyContent = artist.Biography?.Content,
        BiographyReferences = artist.Biography?.References
    };

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (DeathDate <= BirthDate)
        {
            yield return new ValidationResult("The date of death must be after the date of birth.", [nameof(DeathDate)]);
        }

        // The biography is optional as a whole, but the API needs both texts once there is one.
        string?[] biography = [BiographyShortDescription, BiographyContent, BiographyReferences];
        if (biography.All(string.IsNullOrWhiteSpace))
        {
            yield break;
        }

        if (string.IsNullOrWhiteSpace(BiographyShortDescription))
        {
            yield return new ValidationResult("Write a short description, or clear the other biography fields.",
                [nameof(BiographyShortDescription)]);
        }

        if (string.IsNullOrWhiteSpace(BiographyContent))
        {
            yield return new ValidationResult("Write the full biography, or clear the other biography fields.",
                [nameof(BiographyContent)]);
        }
    }
}
