using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace GLMS.Web.ViewModels;

/*
AssignRoleViewModel:
-> Carries form data for the Admin 'Assign Role' action
-> Renders a Role dropdown and a conditional Client dropdown (Client role only)
*/
public class AssignRoleViewModel
{
    public int UserId { get; set; }

    /* Display-only —> shown above the form, not posted back */
    public string UserDisplayName { get; set; } = string.Empty;
    public string CurrentRole { get; set; } = string.Empty;

    [Required(ErrorMessage = "Please select a role.")]
    public string Role { get; set; } = string.Empty;

    /* Only required when Role = "Client" -> validated in controller POST */
    public int? ClientId { get; set; }

    /* Populated by controller before rendering */
    public List<SelectListItem> RoleOptions { get; set; } = [];
    public List<SelectListItem> ClientOptions { get; set; } = [];
}
