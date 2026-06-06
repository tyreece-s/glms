namespace GLMS.Web.Models;

/* UserModel: response shape for GET /api/users and GET /api/users/profile */
public class UserModel
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Username { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public int? ClientId { get; set; }
}
