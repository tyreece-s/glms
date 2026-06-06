using GLMS.API.Models;
using GLMS.API.Enums;
using GLMS.API.DTOs;

namespace GLMS.API.Services;

/* 
Service Interface for Contract:
-> Defines the business logic layer for Contract operations (tdykstra, 2024a).
-> Any Contract returned here has its State property set via ContractStateFactory (Emre Berk Göğer, 2025)
*/

public interface IContractService
{
    // Returns all contracts
    Task<List<Contract>> GetAllAsync();

    // Returns a single contract by Pk
    Task<Contract?> GetByIdAsync(int id);

    // Returns a single contract by Pk with its related Client
    Task<Contract?> GetByIdWithClientAsync(int id);

    // Adds a new contract and optionally saves an attached PDF file
    Task<ValidationResult> AddAsync(Contract contract, IFormFile? file = null);

    // Updates an existing contract and optionally replaces its attached PDF file if not uploaded already
    Task<ValidationResult> UpdateAsync(Contract contract, IFormFile? file = null);

    // Updates only the status of a contract
    Task<ValidationResult> UpdateStatusAsync(int id, ContractStatus newStatus);

    // Deletes a contract only when it has zero service requests. Cascades to the attached PDF on disk.
    Task<ValidationResult> DeleteAsync(int id);

    // LINQ filter > any combination of status, start date, end date
    Task<List<Contract>> SearchAsync(ContractStatus? status, DateTime? from, DateTime? to);

    // Returns all contracts belonging to a specific client -> Client-role scoping
    Task<List<Contract>> GetByClientIdAsync(int clientId);

    // Validates that "from" date is before the "to" date for search filters
    ValidationResult ValidateSearchRange(DateTime? from, DateTime? to);
}