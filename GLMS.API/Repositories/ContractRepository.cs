using GLMS.API.Data;
using GLMS.API.Models;
using GLMS.API.Enums;
using Microsoft.EntityFrameworkCore;

namespace GLMS.API.Repositories;

/* 
Concrete implementation of IContractRepository:
-> All CRUD for Contract entities happens here (tdykstra, n.d.).
*/

public class ContractRepository(GlmsDbContext db) : IContractRepository
{
    private readonly GlmsDbContext _db = db;

    // Fetches all contracts with their related Client ordered by StartDate
    public async Task<List<Contract>> GetAllAsync()
    {
        return await _db.Contracts
            .Include(c => c.Client)
            .OrderBy(c => c.StartDate)
            .ToListAsync();
    }

    // Fetches a single contract by Pk
    public async Task<Contract?> GetByIdAsync(int id)
    {
        return await _db.Contracts.FindAsync(id);
    }

    // Fetches a single contract by Pk with its related Client
    public async Task<Contract?> GetByIdWithClientAsync(int id)
    {
        return await _db.Contracts
            .Include(c => c.Client)
            .Include(c => c.ServiceRequests)
            .FirstOrDefaultAsync(c => c.Id == id);
    }

    // Fetches a single contract by Pk with its ServiceRequests eager-loaded
    // -> Service layer uses .ServiceRequests.Any() to enforce the delete-guard rule
    public async Task<Contract?> GetByIdWithServiceRequestsAsync(int id)
    {
        return await _db.Contracts
            .Include(c => c.ServiceRequests)
            .FirstOrDefaultAsync(c => c.Id == id);
    }

    // LINQ filter:
    // -> dynamically builds the query based on which parameters have values
    // -> filters by status and/or start/end date range.
    public async Task<List<Contract>> GetByStatusAndDateRangeAsync(
        ContractStatus? status,
        DateTime? from,
        DateTime? to)
    {
        var query = _db.Contracts
            .Include(c => c.Client)
            .AsQueryable(); // start with base queryable to build on with dynamic filters (dotnet-bot, 2026b)

        // Append status filter only if a status was provided
        if (status.HasValue)
            query = query.Where(c => c.Status == status.Value);

        // Append start date if provided
        if (from.HasValue)
            query = query.Where(c => c.StartDate >= from.Value);

        // Append end date if provided
        if (to.HasValue)
            query = query.Where(c => c.EndDate <= to.Value);

        return await query
            .OrderBy(c => c.StartDate)
            .ToListAsync(); // execute the created query and return results
    }

    // Fetches all contracts for a specific client -> Client-role scoping (Role system)
    public async Task<List<Contract>> GetByClientIdAsync(int clientId)
    {
        return await _db.Contracts
            .Include(c => c.Client)
            .Where(c => c.ClientId == clientId)
            .OrderBy(c => c.StartDate)
            .ToListAsync();
    }

    // Adds a new contract
    public async Task AddAsync(Contract contract)
    {
        _db.Contracts.Add(contract);
        await _db.SaveChangesAsync();
    }

    // Updates an existing contract
    public async Task UpdateAsync(Contract contract)
    {
        await _db.SaveChangesAsync();
    }

    // Deletes a contract by primary key
    public async Task DeleteAsync(int id)
    {
        var contract = await _db.Contracts.FindAsync(id);
        if (contract is not null)
        {
            _db.Contracts.Remove(contract);
            await _db.SaveChangesAsync();
        }
    }
}