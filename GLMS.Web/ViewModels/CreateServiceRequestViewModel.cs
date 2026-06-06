using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace GLMS.Web.ViewModels;

/*
CreateServiceRequestViewModel:
-> Carries form input data for the ServiceRequest Create form 
   mapped to a ServiceRequestDto by the controller before calling the service layer.
*/

public class CreateServiceRequestViewModel
{
    // int? so null -> "" matches the DropDownListFor optionLabel and shows the placeholder
    [Required(ErrorMessage = "Please select a contract.")]
    public int? ContractId { get; set; }

    [Required(ErrorMessage = "Please enter a description.")]
    [MaxLength(500, ErrorMessage = "Description cannot exceed 500 characters.")]
    public string Description { get; set; } = string.Empty;

    [Required(ErrorMessage = "Please enter a cost amount.")]
    public decimal CostAmount { get; set; }

    [Required(ErrorMessage = "Please select a currency.")]
    public string Currency { get; set; } = "USD";

    public IFormFile? AttachedFile { get; set; }

    // Dropdown options populated by controller before rendering form
    public List<SelectListItem> ContractOptions { get; set; } = [];
    public List<SelectListItem> CurrencyOptions { get; set; } = [];
}