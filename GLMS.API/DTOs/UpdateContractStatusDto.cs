using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using GLMS.API.Enums;

namespace GLMS.API.DTOs;

/* UpdateContractStatusDto: inbound body for PATCH /api/contracts/{id}/status */

public class UpdateContractStatusDto
{
    [Required]
    [JsonRequired]
    public ContractStatus Status { get; set; }
}
