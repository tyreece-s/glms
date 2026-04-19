using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;
using GLMS.Web.Models.Enums;

namespace GLMS.Web.ViewModels;

// ContractFormViewModel.cs
// -> Used by both Create and Edit views
// -> Holds editable contract fields + dropdown option lists + optional PDF upload

public class ContractFormViewModel
{
    // 0 on Create, set on Edit — carried as hidden field through POST
    public int Id { get; set; }

    [Required, MaxLength(150)]
    public string Name { get; set; } = string.Empty;

    // Foreign key — bound to ClientOptions dropdown
    [Required]
    public int ClientId { get; set; }

    public DateTime StartDate { get; set; } = DateTime.Today;
    public DateTime EndDate { get; set; } = DateTime.Today.AddYears(1);

    // Bound to ServiceLevelOptions dropdown
    public ServiceLevel ServiceLevel { get; set; } = ServiceLevel.Standard;

    // Bound to StatusOptions dropdown
    public ContractStatus Status { get; set; } = ContractStatus.Draft;

    // PDF upload — only used on Create, ignored on Edit
    // -> IFormFile cannot exist on EF model — that is why this ViewModel exists
    public IFormFile? File { get; set; }

    // Carried through Edit so the view can show "current file" label
    // -> Also preserved on UpdateAsync so EF doesn't null out the stored filenames
    public string? StoredFileName { get; set; }
    public string? OriginalFileName { get; set; }

    // Populated by controller before rendering — never posted back
    public List<SelectListItem> ClientOptions { get; set; } = [];
    public List<SelectListItem> ServiceLevelOptions { get; set; } = [];
    public List<SelectListItem> StatusOptions { get; set; } = [];
}