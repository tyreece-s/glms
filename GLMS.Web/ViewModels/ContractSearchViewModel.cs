using GLMS.Web.Models;
using GLMS.Web.Models.Enums;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace GLMS.Web.ViewModels;

// ContractSearchViewModel.cs
// -> Carries filter inputs (Status, From, To) and search results in one object
// -> Results == null means search not yet run; empty list means no matches found

public class ContractSearchViewModel
{
    // All filters optional — any combination is valid, matching SearchAsync signature
    public ContractStatus? Status { get; set; }
    public DateTime? From { get; set; }
    public DateTime? To { get; set; }

    // null = not yet searched; empty = searched, no results
    public List<Contract>? Results { get; set; }

    // Status dropdown — populated by controller on both GET and POST
    public List<SelectListItem> StatusOptions { get; set; } = [];
}