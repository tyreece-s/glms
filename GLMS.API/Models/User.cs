using GLMS.API.Enums;

namespace GLMS.API.Models;

// represents a user of the GLMS

public class User
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Username { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string FirebaseUuid { get; set; } = string.Empty;

    // Role-based access control -> assigned by Admin after registration (Plan.md §Role system)
    public UserRole Role { get; set; } = UserRole.Unassigned;

    // FK to Client -> only populated when Role == Client (Plan.md §Role system)
    public int? ClientId { get; set; }
    public Client? Client { get; set; }
}
