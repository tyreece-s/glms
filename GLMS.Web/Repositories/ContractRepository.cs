using GLMS.Web.Data;
using GLMS.Web.Models;
using GLMS.Web.Models.Enums;
using Microsoft.EntityFrameworkCore;

namespace GLMS.Web.Repositories;

// Concrete implementation of IContractRepository
// -> all data access for Contract entities lives here, nowhere else
// -> two methods beyond standard CRUD:
//    -> GetByIdWithClientAsync  : eager loads related Client via .Include() (single SQL JOIN)
//    -> GetByStatusAndDateRangeAsync : LINQ filter using deferred execution (AsQueryable)
//       -> only the filters that are non-null are applied
//       -> EF Core builds one optimised SQL query, no in-memory filtering

public class ContractRepository(GlmsDbContext db) : IContractRepository
{
    private readonly GlmsDbContext _db = db;

    // Fetches all contracts with their related Client eagerly loaded
    // -> ordered by start date for predictable display order
    public async Task<List<Contract>> GetAllAsync()
    {
        return await _db.Contracts
            .Include(c => c.Client)
            .OrderBy(c => c.StartDate)
            .ToListAsync();
    }

    // Fetches a single contract by PK -> returns null if not found
    // -> does NOT load related Client -> use GetByIdWithClientAsync when Client is needed
    public async Task<Contract?> GetByIdAsync(int id)
    {
        return await _db.Contracts.FindAsync(id);
    }

    // Fetches a single contract by PK with its related Client eagerly loaded
    // -> used on detail/edit views where Client.Name must be displayed
    // -> .Include() translates to a SQL JOIN -> one round trip to the database
    public async Task<Contract?> GetByIdWithClientAsync(int id)
    {
        return await _db.Contracts
            .Include(c => c.Client)
            .FirstOrDefaultAsync(c => c.Id == id);
    }

    // LINQ filter: builds a deferred query and applies only the provided filters
    // -> AsQueryable() -> query is not yet sent to SQL at this point
    // -> each .Where() call appends a SQL WHERE clause only if the parameter has a value
    // -> ToListAsync() -> EF Core compiles the final SQL and executes it once
    // -> result is ordered by StartDate for consistent presentation
    public async Task<List<Contract>> GetByStatusAndDateRangeAsync(
        ContractStatus? status,
        DateTime? from,
        DateTime? to)
    {
        var query = _db.Contracts
            .Include(c => c.Client)
            .AsQueryable();

        // Append status filter only if a status was provided
        if (status.HasValue)
            query = query.Where(c => c.Status == status.Value);

        // Append start date lower bound only if provided
        if (from.HasValue)
            query = query.Where(c => c.StartDate >= from.Value);

        // Append end date upper bound only if provided
        if (to.HasValue)
            query = query.Where(c => c.EndDate <= to.Value);

        return await query
            .OrderBy(c => c.StartDate)
            .ToListAsync();
    }

    // Adds a new contract and commits the transaction
    public async Task AddAsync(Contract contract)
    {
        _db.Contracts.Add(contract);
        await _db.SaveChangesAsync();
    }

    // Marks the contract entity as modified and commits the transaction
    public async Task UpdateAsync(Contract contract)
    {
        _db.Contracts.Update(contract);
        await _db.SaveChangesAsync();
    }

    // Finds and removes a contract by PK -> no-op if contract does not exist
    // -> Cascade delete configured in GlmsDbContext will remove related ServiceRequests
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