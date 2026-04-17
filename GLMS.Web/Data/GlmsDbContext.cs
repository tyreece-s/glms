using Microsoft.EntityFrameworkCore;
using GLMS.Web.Models;

namespace GLMS.Web.Data;


// The main database context for the GLMS application.
// -> the bridge between C# models and the SQL Server database.
// -> EF Core uses this class to create tables and relationships.
// -> Primary constructor that accepts config options, injected through DI in program.cs (e.g. conn string, db provider etc.)
// (ajcvickers, 2023a)

public class GlmsDbContext(DbContextOptions<GlmsDbContext> options) : DbContext(options)
{
    // DbSets i.e. the tables in the db (AndriySvyryd, 2023)
    public DbSet<Client> Clients => Set<Client>(); // represents the clients table in the db
    public DbSet<Contract> Contracts => Set<Contract>(); // represents the contracts table in the db
    public DbSet<ServiceRequest> ServiceRequests => Set<ServiceRequest>(); // represents the service requests table in the db

    // Called automatically by EF Core when building the db schema
    // Fluent API used here to configure the things that Data Annotations on the model classes cannot express cleanly:
    // -> Enforce Relationships between entities (one-to-many)
    // -> Cascade delete rules
    // -> Database indexes for query performance
    // (ajcvickers, 2023b)
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Client 1..* Contract
        // -> each contract = one client via ClientId FK
        // -> client deleted, contracts deleted i.e. cascade delete
        modelBuilder.Entity<Client>()
            .HasMany(c => c.Contracts)
            .WithOne(c => c.Client)
            .HasForeignKey(c => c.ClientId)
            .OnDelete(DeleteBehavior.Cascade);

        // Contract 1..* ServiceRequest
        // -> each service request = one contract via ContractId FK
        // -> contract deleted, service requests deleted i.e. cascade delete
        modelBuilder.Entity<Contract>()
            .HasMany(c => c.ServiceRequests)
            .WithOne(sr => sr.Contract)
            .HasForeignKey(sr => sr.ContractId)
            .OnDelete(DeleteBehavior.Cascade);

        // Decimal precission -> SQL Server requires explicit precision and scale for decimal columns.
        modelBuilder.Entity<ServiceRequest>()
            .Property(sr => sr.CostOriginal)
            .HasPrecision(18, 2);

        modelBuilder.Entity<ServiceRequest>()
            .Property(sr => sr.CostZar)
            .HasPrecision(18, 2);

        modelBuilder.Entity<ServiceRequest>()
            .Property(sr => sr.ExchangeRate)
            .HasPrecision(18, 6);

        // Indexes -> lookup structure used by db to speed up queries (e.g. filtering, joining etc.)
        // -> Contracts.ClientId - fast lookup of all contracts for a given client
        // -> ServiceRequests.ContractId - fast lookup of all service requests for a given contract
        // -> Contracts.Status - fast filtering when searching contracts by status
        // -> Fluent API used to define them. (roji, 2023b)

        modelBuilder.Entity<Contract>().HasIndex(c => c.ClientId);
        modelBuilder.Entity<ServiceRequest>().HasIndex(sr => sr.ContractId);
        modelBuilder.Entity<Contract>().HasIndex(c => c.Status);
    }
}

// References:
// - ajcvickers (2023a). DbContext Lifetime, Configuration, and Initialization - EF Core. [online] learn.microsoft.com. Available at: https://learn.microsoft.com/en-us/ef/core/dbcontext-configuration/ [Accessed 17 Apr. 2026].
// - ajcvickers (2023b). Foreign and principal keys in relationships - EF Core. [online] Microsoft.com. Available at: https://learn.microsoft.com/en-us/ef/core/modeling/relationships/foreign-and-principal-keys [Accessed 17 Apr. 2026].
// - AndriySvyryd (2023). Creating and Configuring a Model - EF Core. [online] Microsoft.com. Available at: https://learn.microsoft.com/en-us/ef/core/modeling/ [Accessed 17 Apr. 2026].
// - roji (2023b). Indexes - EF Core. [online] Microsoft.com. Available at: https://learn.microsoft.com/en-us/ef/core/modeling/indexes?tabs=fluent-api [Accessed 17 Apr. 2026].