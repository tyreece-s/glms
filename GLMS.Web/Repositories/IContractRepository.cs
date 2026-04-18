using GLMS.Web.Models;
using GLMS.Web.Models.Enums;

namespace GLMS.Web.Repositories;

// Interface which defines the data access contract for Contract entities
// -> includes standard CRUD + two contract-specific query methods
// -> GetByIdWithClientAsync -> eager loads the related Client (needed for detail/edit views)
// -> GetByStatusAndDateRangeAsync -> exposes LINQ filter signature for the search feature
// -> service layer depends on this abstraction, never on the concrete EF class

public interface IContractRepository
{
    // Returns all contracts —> used by list views
    Task<List<Contract>> GetAllAsync();

    // Returns a single contract by primary key —> returns null if not found
    Task<Contract?> GetByIdAsync(int id);

    // Returns a contract with its related Client eagerly loaded
    // -> avoids lazy-loading issues when Client.Name is needed in views
    Task<Contract?> GetByIdWithClientAsync(int id);

    // LINQ filter: all parameters are optional — any combination is valid
    // -> status null -> no status filter applied
    // -> from/to null -> no date boundary applied on that side
    Task<List<Contract>> GetByStatusAndDateRangeAsync(
        ContractStatus? status,
        DateTime? from,
        DateTime? to);

    // Saves a new contract to the database
    Task AddAsync(Contract contract);

    // Marks an existing contract as modified and saves changes
    Task UpdateAsync(Contract contract);

    // Removes a contract from the database by primary key
    Task DeleteAsync(int id);
}

// tdykstra (n.d.). Implementing the Repository and Unit of Work Patterns in an ASP.NET MVC Application (9 of 10). [online] learn.microsoft.com. Available at: https://learn.microsoft.com/en-us/aspnet/mvc/overview/older-versions/getting-started-with-ef-5-using-mvc-4/implementing-the-repository-and-unit-of-work-patterns-in-an-asp-net-mvc-application [Accessed 18 Apr. 2026].