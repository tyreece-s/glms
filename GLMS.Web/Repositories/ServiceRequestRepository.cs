using GLMS.Web.Data;
using GLMS.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace GLMS.Web.Repositories;

// Concrete implementation of IServiceRequestRepository
// -> all data access for ServiceRequest entities lives here, nowhere else
// -> GetByContractIdAsync: filters at DB level via SQL WHERE, not in memory
//    -> eagerly loads related Contract so views have full context without extra queries

public class ServiceRequestRepository(GlmsDbContext db) : IServiceRequestRepository
{
    private readonly GlmsDbContext _db = db;

    // Fetches all service requests with their related Contract eagerly loaded
    // -> ordered by creation date descending -> most recent requests appear first
    public async Task<List<ServiceRequest>> GetAllAsync()
    {
        return await _db.ServiceRequests
            .Include(sr => sr.Contract)
            .OrderByDescending(sr => sr.CreatedAt)
            .ToListAsync();
    }

    // Fetches a single service request by PK -> returns null if not found
    public async Task<ServiceRequest?> GetByIdAsync(int id)
    {
        return await _db.ServiceRequests
            .Include(sr => sr.Contract)
            .FirstOrDefaultAsync(sr => sr.Id == id);
    }

    // Fetches all service requests linked to a specific contract
    // -> .Where() translates to SQL WHERE ContractId = @contractId -> no in-memory filtering
    // -> ordered by creation date descending -> most recent requests appear first
    public async Task<List<ServiceRequest>> GetByContractIdAsync(int contractId)
    {
        return await _db.ServiceRequests
            .Include(sr => sr.Contract)
            .Where(sr => sr.ContractId == contractId)
            .OrderByDescending(sr => sr.CreatedAt)
            .ToListAsync();
    }

    // Adds a new service request and commits the transaction
    public async Task AddAsync(ServiceRequest serviceRequest)
    {
        _db.ServiceRequests.Add(serviceRequest);
        await _db.SaveChangesAsync();
    }

    // Marks the service request entity as modified and commits the transaction
    public async Task UpdateAsync(ServiceRequest serviceRequest)
    {
        _db.ServiceRequests.Update(serviceRequest);
        await _db.SaveChangesAsync();
    }

    // Finds and removes a service request by PK -> no-op if it does not exist
    public async Task DeleteAsync(int id)
    {
        var serviceRequest = await _db.ServiceRequests.FindAsync(id);
        if (serviceRequest is not null)
        {
            _db.ServiceRequests.Remove(serviceRequest);
            await _db.SaveChangesAsync();
        }
    }
}