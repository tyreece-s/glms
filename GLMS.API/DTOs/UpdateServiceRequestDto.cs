using System.ComponentModel.DataAnnotations;
using GLMS.API.Enums;

namespace GLMS.API.DTOs;

/* UpdateServiceRequestDto: inbound body for PUT /api/servicerequests/{id} */

public class UpdateServiceRequestDto
{
    [Required]
    [StringLength(500)]
    public string Description { get; set; } = string.Empty;

    [Required]
    public ServiceRequestStatus Status { get; set; }
}
