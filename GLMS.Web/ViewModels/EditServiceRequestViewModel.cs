using System.ComponentModel.DataAnnotations;
using GLMS.Web.Models.Enums;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace GLMS.Web.ViewModels;

/*
EditServiceRequestViewModel:
-> Carries form input data for the ServiceRequest Edit form -
   cost, currency, and rate are read-only after creation for audit trail.
*/

public class EditServiceRequestViewModel
{
    public int Id { get; set; }

    public int ContractId { get; set; }

    [Required(ErrorMessage = "Please enter a description.")]
    [MaxLength(500, ErrorMessage = "Description cannot exceed 500 characters.")]
    public string Description { get; set; } = string.Empty;

    [Required(ErrorMessage = "Please select a status.")]
    public ServiceRequestStatus Status { get; set; }

    // Read-only display fields set by controller on GET, never posted back
    public string? ContractName { get; set; }
    public decimal CostOriginal { get; set; }
    public string OriginalCurrency { get; set; } = string.Empty;
    public decimal CostZar { get; set; }
    public decimal ExchangeRate { get; set; }
    public string? StoredFileName { get; set; }
    public string? OriginalFileName { get; set; }
    public IFormFile? AttachedFile { get; set; }
    public List<SelectListItem> StatusOptions { get; set; } = [];
}
