namespace GLMS.Web.Models;

// represents a user of the GLMS

public class User
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Username { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string FirebaseUuid { get; set; } = string.Empty;
}
