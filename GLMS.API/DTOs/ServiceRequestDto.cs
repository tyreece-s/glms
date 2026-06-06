namespace GLMS.API.DTOs;

/*
ServiceRequestDto:
-> Carries form data from ServiceRequestsController into ServiceRequestService (Rick-Anderson, n.d.)
-> Bundles the inputs the CoR chain and Strategy Pattern need to validate and process a ServiceRequest (Refactoring Guru, n.d.) (Refactoring Guru, 2014a)
-> IFormFile cannot live on an EF entity - this DTO bridges the form submission and the service layer (jongalloway, 2022)
*/

public class ServiceRequestDto
{
    public int ContractId { get; set; }
    public string Description { get; set; } = string.Empty;
    public decimal CostAmount { get; set; }
    public string Currency { get; set; } = "USD"; // defaults to USD if not provided
    public IFormFile? AttachedFile { get; set; } // optional file attachment
}
