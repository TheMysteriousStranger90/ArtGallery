using System.ComponentModel.DataAnnotations;

namespace ArtGallery.ClientApp.ViewModels;

public sealed class RegisterViewModel
{
    [Required(ErrorMessage = "Enter your first name.")]
    [StringLength(50, ErrorMessage = "Use at most 50 characters.")]
    public string? FirstName { get; set; }

    [Required(ErrorMessage = "Enter your last name.")]
    [StringLength(50, ErrorMessage = "Use at most 50 characters.")]
    public string? LastName { get; set; }

    [Required(ErrorMessage = "Enter your email address.")]
    [EmailAddress(ErrorMessage = "Enter an email address such as name@example.com.")]
    [StringLength(100, ErrorMessage = "Use at most 100 characters.")]
    public string? Email { get; set; }

    /// <summary>The same rules as the API (RegisterCommandValidator).</summary>
    [Required(ErrorMessage = "Choose a password.")]
    [RegularExpression(@"(?=.*[a-z])(?=.*[A-Z])(?=.*\d).{6,}",
        ErrorMessage = "Use at least 6 characters with an uppercase letter, a lowercase letter and a number.")]
    public string? Password { get; set; }

    [Required(ErrorMessage = "Enter the password again.")]
    [Compare(nameof(Password), ErrorMessage = "The passwords are different.")]
    public string? ConfirmPassword { get; set; }

    [Range(typeof(bool), "true", "true", ErrorMessage = "Accept the terms to create an account.")]
    public bool AcceptTerms { get; set; }
}
