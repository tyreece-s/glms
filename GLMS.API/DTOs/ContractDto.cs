using System.ComponentModel.DataAnnotations;
using GLMS.API.Enums;

namespace GLMS.API.DTOs;

/* ContractDto: inbound request body for POST /api/contracts and PUT /api/contracts/{id} */

public class ContractDto
{
    [Required]
    [StringLength(150)]
    public string Name { get; set; } = string.Empty;

    [Range(1, int.MaxValue)]
    public int ClientId { get; set; }

    public DateTime StartDate { get; set; } = DateTime.Today;

    public DateTime EndDate { get; set; } = DateTime.Today.AddYears(1);

    public ServiceLevel ServiceLevel { get; set; } = ServiceLevel.Standard;

    public ContractStatus Status { get; set; } = ContractStatus.Draft;
}
