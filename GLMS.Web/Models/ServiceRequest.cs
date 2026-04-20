using System.ComponentModel.DataAnnotations;
using GLMS.Web.Models.Enums;
using Microsoft.EntityFrameworkCore;
namespace GLMS.Web.Models;

// Represents the ServiceRequest Entity

public class ServiceRequest
{
    public int Id { get; set; }

    // Foreign key —> every service request belongs to exactly one contract
    public int ContractId { get; set; }
    public Contract? Contract { get; set; }

    [Required, MaxLength(500)]
    public string Description { get; set; } = string.Empty;

    // Decimal precision required by sql server for decimal columns. (roji, 2023a)
    [Range(0, double.MaxValue), Precision(18, 2)]
    public decimal CostOriginal { get; set; } // amount in original chosen currency (e.g. USD or EUR)

    [Required, MaxLength(3)]
    public string OriginalCurrency { get; set; } = "USD"; // default to USD

    [Precision(18, 2)]
    public decimal CostZar { get; set; } // converted ZAR amount -> calculated by the Strategy pattern at creation time (Refactoring Guru, 2014)

    [Precision(18, 6)] // exchange rate needs more decimal places for accuracy
    public decimal ExchangeRate { get; set; } // rate at time of conversion -> stored for auditing and history

    public ServiceRequestStatus Status { get; set; } = ServiceRequestStatus.Pending;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // File attachment (optional)
    // -> StoredFileName: UUID.pdf on disk -> prevents filename collisions between requests
    // -> OriginalFileName: user's original filename -> restored when user downloads
    [MaxLength(255)]
    public string? StoredFileName { get; set; }

    [MaxLength(255)]
    public string? OriginalFileName { get; set; }
}

// References:
// - Refactoring Guru (2014). Strategy. [online] Refactoring.guru. Available at: https://refactoring.guru/design-patterns/strategy [Accessed 17 Apr. 2026].
// - roji (2023a). Entity Properties - EF Core. [online] Microsoft.com. Available at: https://learn.microsoft.com/en-us/ef/core/modeling/entity-properties?tabs=data-annotations%2Cwith-nrt [Accessed 17 Apr. 2026].