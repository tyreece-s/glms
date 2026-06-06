using System.ComponentModel.DataAnnotations;
using GLMS.API.Enums;

namespace GLMS.API.DTOs;

/* UpdateContractStatusDto: inbound body for PATCH /api/contracts/{id}/status */

public class UpdateContractStatusDto
{
    [Required]
    public ContractStatus Status { get; set; }
}
