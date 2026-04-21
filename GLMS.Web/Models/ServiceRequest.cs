using System.ComponentModel.DataAnnotations;
using GLMS.Web.Models.Enums;
using Microsoft.EntityFrameworkCore;
namespace GLMS.Web.Models;

/* 
ServiceRequest Entity:
-> Represents a Service Request made under a Contract
-> Minimal data annotations, view model does the heavy lifting for validation and formatting (roji, 2023a)
*/

public class ServiceRequest
{
    public int Id { get; set; }

    // Foreign key —> every service request belongs to exactly one contract (AndriySvyryd, 2022)
    public int ContractId { get; set; }
    public Contract? Contract { get; set; }

    [Required, MaxLength(500)]
    public string Description { get; set; } = string.Empty;

    [Range(0, double.MaxValue), Precision(18, 2)] // Decimal precision required by sql server for decimal columns. (roji, 2023a)
    public decimal CostOriginal { get; set; } // amount in original chosen currency (e.g. USD or EUR)

    [Required, MaxLength(3)]
    public string OriginalCurrency { get; set; } = "USD"; // default to USD

    [Precision(18, 2)]
    public decimal CostZar { get; set; } // converted ZAR amount -> calculated by the Strategy pattern at creation time (Refactoring Guru, 2014)

    [Precision(18, 6)] // exchange rate needs more decimal places for accuracy
    public decimal ExchangeRate { get; set; } // rate at time of conversion -> stored for auditing and history

    public ServiceRequestStatus Status { get; set; } = ServiceRequestStatus.Pending; // default to Pending for new service requests
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Optional file attachment fields
    [MaxLength(255)]
    public string? StoredFileName { get; set; }

    [MaxLength(255)]
    public string? OriginalFileName { get; set; }
}