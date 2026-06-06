using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using GLMS.API.Enums;
using GLMS.API.Patterns.State;

namespace GLMS.API.Models;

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

    // Navigation property -> tells EF Core that one contract can have many service requests (SamMonoRT, 2023)
    public ICollection<ServiceRequest> ServiceRequests { get; set; } = [];

    // [NotMapped] tells EF Core to ignore this property completely (SamMonoRT, 2023)
    // -> this is a runtime-only object used by ContractStateFactory after loading from DB (tdykstra, 2025a) (Softinbit, 2023)
    // -> storing it in the DB means storing C# object references i.e. not logical (Softinbit, 2023)
    // -> [JsonIgnore] prevents System.Text.Json from attempting to serialize the concrete runtime type
    //    through the IContractState interface declaration, which throws NotSupportedException in .NET 9+ (gewarren, 2025b)
    [NotMapped]
    [System.Text.Json.Serialization.JsonIgnore]
    public IContractState? State { get; set; } // e.g. used by CoR pattern to determine allowed service request actions based on Status (Refactoring Guru, n.d.)
}
