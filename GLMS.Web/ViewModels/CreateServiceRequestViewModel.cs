using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace GLMS.Web.ViewModels;

// CreateServiceRequestViewModel.cs
// -> Carries form fields for creating a service request + dropdown options
// -> Wraps ServiceRequestDto fields — controller maps this into a dto before calling service
// -> ContractOptions: only Active contracts — enforced by controller query, not service
// -> CurrencyOptions: USD and EUR — matches registered strategies in Program.cs

public class CreateServiceRequestViewModel
{
    [Required]
    public int ContractId { get; set; }

    [Required, MaxLength(500)]
    public string Description { get; set; } = string.Empty;

    [Required, Range(0.01, double.MaxValue, ErrorMessage = "Cost must be greater than zero.")]
    public decimal CostAmount { get; set; }

    [Required]
    public string Currency { get; set; } = "USD";

    // Optional PDF attachment
    public IFormFile? AttachedFile { get; set; }

    // Populated by controller before render — never posted back
    public List<SelectListItem> ContractOptions { get; set; } = [];
    public List<SelectListItem> CurrencyOptions { get; set; } = [];
}