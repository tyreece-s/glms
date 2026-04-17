using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace GLMS.Web.Models;

// Represents the Client Entity

// EF Core knows:
// -> by naming convention whether a property is a primary key, column, foreign key etc (eg. Id -> PK) (roji, 2023a)
// -> by data annotations for validation rules etc (eg. [Required]) (roji, 2023a)
// -> by navigation properties how entities relate to each other (eg. ICollection<Contract> -> one Client has many Contracts) (Microsoft, 2023)

// Fluent API config will be used to handle advanced mapping scenarios (e.g cascade deletes, indexes etc.) (SamMonoRT, 2020)

public class Client
{
    public int Id { get; set; }

    [Required, MaxLength(100)]
    public string Name { get; set; } = string.Empty;

    // Contact details split into sub-fields
    [Required, MaxLength(100), EmailAddress]
    public string Email { get; set; } = string.Empty;

    [MaxLength(20), Phone]
    public string? PhoneNumber { get; set; }

    [MaxLength(300)]
    public string? Address { get; set; }

    [Required, MaxLength(50)]
    public string Region { get; set; } = string.Empty;

    // Nav property -> one Client can have many Contracts (1-to-many)
    public ICollection<Contract> Contracts { get; set; } = [];
}

// References:
// - Microsoft (2023). Relationship navigations - EF Core. [online] Microsoft.com. Available at: https://learn.microsoft.com/en-us/ef/core/modeling/relationships/navigations [Accessed 17 Apr. 2026].
// - roji (2023). Entity Properties - EF Core. [online] Microsoft.com. Available at: https://learn.microsoft.com/en-us/ef/core/modeling/entity-properties?tabs=data-annotations%2Cwith-nrt [Accessed 17 Apr. 2026].
// - SamMonoRT (2020). Fluent API - Configuring and Mapping Properties and Types - EF6. [online] Microsoft.com. Available at: https://learn.microsoft.com/en-us/ef/ef6/modeling/code-first/fluent/types-and-properties [Accessed 17 Apr. 2026].