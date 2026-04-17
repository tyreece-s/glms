namespace GLMS.Web.DTOs;

// ServiceRequest DTO —> a simple data shape that carries form data from the controller into the service layer without exposing EF entities. (Rick-Anderson, n.d.)

public class ServiceRequestDto
{
    public int ContractId { get; set; }
    public string Description { get; set; } = string.Empty;
    public decimal CostAmount { get; set; }
    public string Currency { get; set; } = "USD"; // default to USD if not provided
    public IFormFile? AttachedFile { get; set; } // optional file attachment
}

// References:
// - Rick-Anderson (n.d.). Create Data Transfer Objects (DTOs). [online] learn.microsoft.com. Available at: https://learn.microsoft.com/en-us/aspnet/web-api/overview/data/using-web-api-with-entity-framework/part-5 [Accessed 17 Apr. 2026].