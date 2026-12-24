using System.ComponentModel.DataAnnotations;

namespace ArtGallery.ClientApp.ViewModels;

public sealed class UserEditModel
{
    [Required(ErrorMessage = "Enter the first name.")]
    [StringLength(50, ErrorMessage = "Use at most 50 characters.")]
    public string? FirstName { get; set; }

    [Required(ErrorMessage = "Enter the last name.")]
    [StringLength(50, ErrorMessage = "Use at most 50 characters.")]
    public string? LastName { get; set; }

    [Required(ErrorMessage = "Enter the email address.")]
    [EmailAddress(ErrorMessage = "Enter an email address such as name@example.com.")]
    [StringLength(100, ErrorMessage = "Use at most 100 characters.")]
    public string? Email { get; set; }

    [Required(ErrorMessage = "Enter the username.")]
    [StringLength(50, ErrorMessage = "Use at most 50 characters.")]
    public string? UserName { get; set; }
}
