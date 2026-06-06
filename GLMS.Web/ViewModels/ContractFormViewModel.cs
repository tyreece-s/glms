using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;
using GLMS.Web.Models.Enums;

namespace GLMS.Web.ViewModels;

/*
ContractFormViewModel:
-> Carries form data for Contract Create and Edit views
-> Shapes the data for Contract Create and Edit forms (jongalloway, 2022)
-> Not an EF entity, never saved, not for inter-layer transfer (Stonis, 2022)
-> Exists because IFormFile cannot live on an EF model and carries IFormFile fields 
   for uploads and Data Annotations for format-only validation (jongalloway, 2022)
-> Dropdown options populated by controller before rendering form (Saini, 2021)   
*/

public class ContractFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Please enter a contract name.")]
    [MaxLength(150, ErrorMessage = "Contract name cannot exceed 150 characters.")]
    public string Name { get; set; } = string.Empty;

    // Foreign key —> bound to ClientOptions dropdown
    // int? so null -> "" which matches the DropDownListFor optionLabel and shows the placeholder
    [Required(ErrorMessage = "Please select a client.")]
    public int? ClientId { get; set; }

    public DateTime StartDate { get; set; } = DateTime.Today;
    public DateTime EndDate { get; set; } = DateTime.Today.AddYears(1);

    // Bound to ServiceLevelOptions dropdown
    [Display(Name = "Service Level")]
    public ServiceLevel ServiceLevel { get; set; } = ServiceLevel.Standard;

    // Bound to StatusOptions dropdown
    public ContractStatus Status { get; set; } = ContractStatus.Draft;

    public IFormFile? File { get; set; }

    // Display-only values set by controller
    public string? StoredFileName { get; set; }
    public string? OriginalFileName { get; set; }

    // Populated by controller before rendering —> never posted back
    public List<SelectListItem> ClientOptions { get; set; } = [];
    public List<SelectListItem> ServiceLevelOptions { get; set; } = [];
    public List<SelectListItem> StatusOptions { get; set; } = [];
}