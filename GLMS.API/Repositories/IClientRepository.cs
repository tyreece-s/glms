using GLMS.API.Models;

namespace GLMS.API.Repositories;

/* 
Repository Interface for Client:
-> Defines the data access behaviour i.e. CRUD for Client entities.
-> This pattern separates the data access layer from business layer (Archiveddocs, 2010).
-> Service layer depends on this abstraction and never touches the DbContext directly (Archiveddocs, 2010).
-> Controller layer depends on the service layer and remains unaware of this implementation (tdykstra, n.d.). 
-> Facilitates Test Driven Development (TDD) and allows services to be tested with Moq, 
   so no real database needed in tests (tdykstra, n.d.). 
*/

public interface IClientRepository
{
    // Returns all clients
    Task<List<Client>> GetAllAsync();

    // Returns a single client by primary key
    Task<Client?> GetByIdAsync(int id);

    // Returns a single client with its Contracts eager-loaded
    // -> Used by the delete-guard rule: a client with any contract may not be deleted
    Task<Client?> GetByIdWithContractsAsync(int id);

    // Adds a new client to the database
    Task AddAsync(Client client);

    // Updates an existing client in the database
    Task UpdateAsync(Client client);

    // Deletes a client from the database by primary key
    Task DeleteAsync(int id);
}