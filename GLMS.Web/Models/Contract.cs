using System.ComponentModel.DataAnnotations;
using GLMS.Web.Models.Enums;

namespace GLMS.Web.Models;

/*
Contract Entity:
-> Represents a contract between TechMove and a client
-> Minimal data annotations, view model does the heavy lifting for validation and formatting (roji, 2023a)
*/

public class Contract
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    // Foreign key —> links this contract to its parent client (AndriySvyryd, 2022)
    public int ClientId { get; set; }
    public Client? Client { get; set; }

    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public ServiceLevel ServiceLevel { get; set; } = ServiceLevel.Standard; // default to Standard for new contracts
    public ContractStatus Status { get; set; } = ContractStatus.Draft; // default to Draft for new contracts

    [MaxLength(255)]
    public string? StoredFileName { get; set; } // UUID.pdf —> lives on disk, prevents overwrites

    [MaxLength(255)]
    public string? OriginalFileName { get; set; } // original filename —> restored on download

    // Navigation property -> one contract can have many service requests (SamMonoRT, 2023)
    public ICollection<ServiceRequest> ServiceRequests { get; set; } = [];
}