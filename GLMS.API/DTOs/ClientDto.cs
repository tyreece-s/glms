using System.ComponentModel.DataAnnotations;

namespace GLMS.API.DTOs;

/* ClientDto: inbound request body for POST /api/clients and PUT /api/clients/{id} */

public class ClientDto
{
    [Required]
    [StringLength(100)]
    public string Name { get; set; } = string.Empty;

    [Required]
    [StringLength(50)]
    [EmailAddress]
    public string Email { get; set; } = string.Empty;

    [StringLength(20)]
    [Phone]
    public string? PhoneNumber { get; set; }

    [StringLength(300)]
    public string? Address { get; set; }

    [Required]
    [StringLength(50)]
    public string Region { get; set; } = string.Empty;
}
