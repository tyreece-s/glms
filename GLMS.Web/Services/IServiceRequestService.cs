using GLMS.Web.DTOs;
using GLMS.Web.Models;
using GLMS.Web.Models.Enums;

namespace GLMS.Web.Services;

/*
IServiceRequestService:
-> Defines the business logic layer for ServiceRequest operations (tdykstra, 2024a).
-> Owns the CoR chain + strategy dictionary (Oussama Belhadi, 2025).
*/

public interface IServiceRequestService
{
    // Get all Service Requests
    Task<List<ServiceRequest>> GetAllAsync();

    // Return all service requests linked to a specific contract
    Task<List<ServiceRequest>> GetByContractIdAsync(int contractId);

    // Get a single Service Request by Pk
    Task<ServiceRequest?> GetByIdAsync(int id);

    // Creates a new service request from the provided DTO
    // -> CoR validation -> strategy selection -> exchange rate fetch -> ZAR conversion -> persist
    // -> Returns ValidationResult so controller can show errors without exceptions
    Task<ValidationResult> CreateAsync(ServiceRequestDto dto);

    // Updates an existing service request with new values and an optional new file upload if one was not uploaded
    Task<ValidationResult> UpdateAsync(int id, string description, ServiceRequestStatus status, IFormFile? newFile);

    // Deletes a service request only when its Status is Pending. Cascades to the attached file on disk.
    Task<ValidationResult> DeleteAsync(int id);
}