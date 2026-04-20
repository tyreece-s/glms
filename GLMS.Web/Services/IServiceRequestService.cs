using GLMS.Web.DTOs;
using GLMS.Web.Models;

namespace GLMS.Web.Services;

// IServiceRequestService.cs
// Service interface for all service request operations
// -> CreateAsync takes a DTO, not a raw entity — creation involves validation,
//    currency conversion, and optional file handling before DB write
// -> Controllers depend on this abstraction, never on the concrete service

public interface IServiceRequestService
{
    // Gets all service requests across all contracts
    Task<List<ServiceRequest>> GetAllAsync();

    // -> Returns all service requests for a given contract (for list views)
    Task<List<ServiceRequest>> GetByContractIdAsync(int contractId);

    Task<ServiceRequest?> GetByIdAsync(int id);

    // -> Full creation pipeline: CoR validation -> strategy selection
    //    -> exchange rate fetch -> ZAR conversion -> persist
    // -> Returns ValidationResult so controller can show errors without exceptions
    Task<ValidationResult> CreateAsync(ServiceRequestDto dto);

    // Updates description, status, and optionally replaces the attached file
    // -> If a new file is provided: old file deleted from disk, new file saved, both filenames updated
    // -> If no new file: existing filenames left unchanged
    Task UpdateAsync(ServiceRequest serviceRequest, IFormFile? newFile);

    Task DeleteAsync(int id);
}