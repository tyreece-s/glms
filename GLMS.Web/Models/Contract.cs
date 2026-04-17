using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using GLMS.Web.Models.Enums;
using GLMS.Web.Patterns.State;

namespace GLMS.Web.Models;

// Represents the Contract Entity

public class Contract
{
    public int Id { get; set; }

    [Required, MaxLength(150)]
    public string Name { get; set; } = string.Empty;

    // Foreign key —> links this contract to its parent client (AndriySvyryd, 2022)
    public int ClientId { get; set; }
    public Client? Client { get; set; }

    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public ServiceLevel ServiceLevel { get; set; } = ServiceLevel.Standard;
    public ContractStatus Status { get; set; } = ContractStatus.Draft; // default to Draft for new contracts

    [MaxLength(255)]
    public string? StoredFileName { get; set; } // UUID.pdf —> lives on disk, prevents overwrites

    [MaxLength(255)]
    public string? OriginalFileName { get; set; } // original filename —> restored on download

    // Nav property -> one Contract can have many ServiceRequests (1-to-many)
    public ICollection<ServiceRequest> ServiceRequests { get; set; } = [];

    // [NotMapped] tells EF Core to ignore this property completely (Microsoft, 2023)
    // -> this is a runtime-only object used by ContractStateFactory after loading from DB.
    // -> storing it in the DB means storing C# object references i.e. not logical
    [NotMapped]
    public IContractState? State { get; set; }
}


// References:
// - AndriySvyryd (2022). Keys - EF Core. [online] learn.microsoft.com. Available at: https://learn.microsoft.com/en-us/ef/core/modeling/keys?tabs=data-annotations [Accessed 17 Apr. 2026].
// - Microsoft (2023). Relationship navigations - EF Core. [online] Microsoft.com. Available at: https://learn.microsoft.com/en-us/ef/core/modeling/relationships/navigations [Accessed 17 Apr. 2026].