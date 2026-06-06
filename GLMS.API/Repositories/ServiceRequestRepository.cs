using GLMS.API.Data;
using GLMS.API.Models;
using Microsoft.EntityFrameworkCore;

namespace GLMS.API.Repositories;

/* 
Concrete implementation of IServiceRequestRepository:
-> All CRUD for ServiceRequest entities happens here (tdykstra, n.d.).
*/

public class ServiceRequestRepository(GlmsDbContext db) : IServiceRequestRepository
{
    private readonly GlmsDbContext _db = db;

    // Fetches all service requests with their related Contract
    public async Task<List<ServiceRequest>> GetAllAsync()
    {
        return await _db.ServiceRequests
            .Include(sr => sr.Contract)
            .OrderByDescending(sr => sr.CreatedAt)
            .ToListAsync();
    }

    // Fetches a single service request by PK
    public async Task<ServiceRequest?> GetByIdAsync(int id)
    {
        return await _db.ServiceRequests
            .Include(sr => sr.Contract)
            .FirstOrDefaultAsync(sr => sr.Id == id);
    }

    // Fetches all service requests linked to a specific contract
    public async Task<List<ServiceRequest>> GetByContractIdAsync(int contractId)
    {
        return await _db.ServiceRequests
            .Include(sr => sr.Contract)
            .Where(sr => sr.ContractId == contractId)
            .OrderByDescending(sr => sr.CreatedAt)
            .ToListAsync();
    }

    // Fetches all service requests whose parent contract belongs to a specific client -> Client-role scoping (Role system)
    public async Task<List<ServiceRequest>> GetByClientIdAsync(int clientId)
    {
        return await _db.ServiceRequests
            .Include(sr => sr.Contract)
            .Where(sr => sr.Contract!.ClientId == clientId)
            .OrderByDescending(sr => sr.CreatedAt)
            .ToListAsync();
    }

    // Adds a new service request
    public async Task AddAsync(ServiceRequest serviceRequest)
    {
        _db.ServiceRequests.Add(serviceRequest);
        await _db.SaveChangesAsync();
    }

    // Updates an existing service request
    public async Task UpdateAsync(ServiceRequest serviceRequest)
    {
        await _db.SaveChangesAsync();
    }

    // Deletes a service request by PK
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