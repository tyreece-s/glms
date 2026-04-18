using GLMS.Web.Models;

namespace GLMS.Web.Repositories;

// Interface which defines the data access behaviour for Client entities
// -> service layer depends on this abstraction, never on the concrete EF class
// -> enables mock injection in unit tests without hitting a real database
// -> implements the Repository pattern —> separates data access from business logic (tdykstra, n.d.)

public interface IClientRepository
{
    // Returns all clients —> used by dropdowns and list views
    Task<List<Client>> GetAllAsync();

    // Returns a single client by primary key —> returns null if not found
    Task<Client?> GetByIdAsync(int id);

    // Saves a new client to the database
    Task AddAsync(Client client);

    // Marks an existing client as modified and saves changes
    Task UpdateAsync(Client client);

    // Removes a client from the database by primary key
    Task DeleteAsync(int id);
}

// tdykstra (n.d.). Implementing the Repository and Unit of Work Patterns in an ASP.NET MVC Application (9 of 10). [online] learn.microsoft.com. Available at: https://learn.microsoft.com/en-us/aspnet/mvc/overview/older-versions/getting-started-with-ef-5-using-mvc-4/implementing-the-repository-and-unit-of-work-patterns-in-an-asp-net-mvc-application [Accessed 18 Apr. 2026].