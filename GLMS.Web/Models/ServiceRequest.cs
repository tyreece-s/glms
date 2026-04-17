using System.ComponentModel.DataAnnotations;
using GLMS.Web.Models.Enums;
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

    [Range(0, double.MaxValue)]
    public decimal CostOriginal { get; set; } // amount in original chosen currency (e.g. USD or EUR)

    [Required, MaxLength(3)]
    public string OriginalCurrency { get; set; } = "USD"; // default to USD

    public decimal CostZar { get; set; } // converted ZAR amount -> calculated by the Strategy pattern at creation time (Refactoring Guru, 2014)
    public decimal ExchangeRate { get; set; } // rate at time of conversion -> stored for auditing and history
    public ServiceRequestStatus Status { get; set; } = ServiceRequestStatus.Pending;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

// References:
// - Refactoring Guru (2014). Strategy. [online] Refactoring.guru. Available at: https://refactoring.guru/design-patterns/strategy [Accessed 17 Apr. 2026].