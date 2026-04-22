using System.ComponentModel.DataAnnotations;

namespace GLMS.Web.ViewModels;

// ViewModel for authentication operations, containing properties for email, password, name, and username, along with validation attributes to ensure required fields and valid email format.

public class AuthViewModel
{
    [Required(ErrorMessage = "Email is required")]
    [EmailAddress(ErrorMessage = "Enter a valid email address")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Password is required")]
    public string Password { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;
    public string Username { get; set; } = string.Empty;
}
