using System.ComponentModel.DataAnnotations;
using GLMS.API.Enums;

namespace GLMS.API.DTOs;

/* AssignRoleDto: inbound body for PATCH /api/users/{id}/role */

public class AssignRoleDto
{
    [Required]
    public UserRole Role { get; set; }

    /* ClientId is required when Role == Client —> controller validates this */
    public int? ClientId { get; set; }
}
