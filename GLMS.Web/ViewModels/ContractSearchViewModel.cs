using GLMS.Web.Models;
using GLMS.Web.Models.Enums;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace GLMS.Web.ViewModels;


/*
ContractSearchViewModel:
-> Carries filter input data for Search (Status, From, To) and results for display
*/

public class ContractSearchViewModel
{
    // All filters optional —> any combination is valid
    public ContractStatus? Status { get; set; }
    public DateTime? From { get; set; }
    public DateTime? To { get; set; }

    // null = not yet searched | empty = searched, no results
    public List<Contract>? Results { get; set; }

    // Status dropdown
    public List<SelectListItem> StatusOptions { get; set; } = [];
}