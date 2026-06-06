using System.ComponentModel.DataAnnotations;

namespace GLMS.API.Models;

/*
Client Entity:
-> Represents a customer of TechMove
-> Data annotations for formatting + validations e.g. [Required(..)] (roji, 2023a)
-> Naming convention tells EF Core what col a property is e.g. Id == PK (roji, 2023a)
-> Fluent API config will be used to handle advanced mapping scenarios in GlmsDbContext (e.g cascade deletes, indexes etc.) (SamMonoRT, 2020)
*/

public class Client
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Please enter a Name for the client.")]
    [MaxLength(100, ErrorMessage = "Name cannot exceed 100 characters.")]
    public string Name { get; set; } = string.Empty;

    // Contact details split into sub-fields

    [Required(ErrorMessage = "Please enter an Email for the client.")]
    [MaxLength(50, ErrorMessage = "Email cannot exceed 50 characters.")]
    [EmailAddress(ErrorMessage = "Please enter a valid email address.")]
    public string Email { get; set; } = string.Empty;

    [Display(Name = "Phone Number")]
    [MaxLength(20, ErrorMessage = "Phone number cannot exceed 20 characters.")]
    [Phone(ErrorMessage = "Please enter a valid phone number.")]
    public string? PhoneNumber { get; set; }

    [MaxLength(300, ErrorMessage = "Address cannot exceed 300 characters.")]
    public string? Address { get; set; }

    [Required(ErrorMessage = "Please enter a Region for the client.")]
    [MaxLength(50, ErrorMessage = "Region cannot exceed 50 characters.")]
    public string Region { get; set; } = string.Empty;

    // Navigation property -> tells EF Core that one client can have many contracts (SamMonoRT, 2023)
    public ICollection<Contract> Contracts { get; set; } = [];
}
