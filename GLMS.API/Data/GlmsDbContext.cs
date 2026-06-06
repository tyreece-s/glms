using Microsoft.EntityFrameworkCore;
using GLMS.API.Models;
using GLMS.API.Enums;

namespace GLMS.API.Data;

/*
GlmsDbContext:
-> EF Core database context — the bridge between C# models and the SQL Server database (ajcvickers, 2023a).
-> Exposes DbSet<Client>, DbSet<Contract>, DbSet<ServiceRequest> to EF Core as the three tables to create (ajcvickers, 2023a).
-> OnModelCreating uses Fluent API only for relationships, cascade rules, decimal precision,
   and indexes — field-level constraints stay as Data Annotations on the models (SamMonoRT, 2020) (ajcvickers, 2023b)
*/

public class GlmsDbContext(DbContextOptions<GlmsDbContext> options) : DbContext(options)
{
    // DbSets i.e. the tables in the db (AndriySvyryd, 2023)
    public DbSet<Client> Clients => Set<Client>(); // represents the clients table in the db
    public DbSet<Contract> Contracts => Set<Contract>(); // represents the contracts table in the db
    public DbSet<ServiceRequest> ServiceRequests => Set<ServiceRequest>(); // represents the service requests table in the db
    public DbSet<User> Users => Set<User>(); // represents the users table in the db

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Client 1..* Contract
        // -> each contract = one client via ClientId FK
        // -> cant delete a client when contracts still reference it
        modelBuilder.Entity<Client>()
            .HasMany(c => c.Contracts)
            .WithOne(c => c.Client)
            .HasForeignKey(c => c.ClientId)
            .OnDelete(DeleteBehavior.Restrict);

        // Contract 1..* ServiceRequest
        // -> each service request = one contract via ContractId FK
        // -> cant delete a contract when service requests still reference it
        modelBuilder.Entity<Contract>()
            .HasMany(c => c.ServiceRequests)
            .WithOne(sr => sr.Contract)
            .HasForeignKey(sr => sr.ContractId)
            .OnDelete(DeleteBehavior.Restrict);

        // User optional FK -> Client
        // -> only populated when Role == Client, scopes data access to that client
        // -> cant delete a client while a user is linked to it
        modelBuilder.Entity<User>()
            .HasOne(u => u.Client)
            .WithMany()
            .HasForeignKey(u => u.ClientId)
            .OnDelete(DeleteBehavior.Restrict)
            .IsRequired(false);

        // Store UserRole as string so DB values are human-readable (Reddy, 2025)
        modelBuilder.Entity<User>()
            .Property(u => u.Role)
            .HasConversion<string>();

        // Decimal precision -> SQL Server requires explicit precision and scale for decimal columns (roji, 2023a)
        modelBuilder.Entity<ServiceRequest>()
            .Property(sr => sr.CostOriginal)
            .HasPrecision(18, 2);

        modelBuilder.Entity<ServiceRequest>()
            .Property(sr => sr.CostZar)
            .HasPrecision(18, 2);

        modelBuilder.Entity<ServiceRequest>()
            .Property(sr => sr.ExchangeRate)
            .HasPrecision(18, 6);

        // Indexes -> lookup structure used by db to speed up queries e.g. filtering, joining etc. (roji, 2023b)
        // -> Contracts.ClientId - fast lookup of all contracts for a given client
        // -> ServiceRequests.ContractId - fast lookup of all service requests for a given contract
        // -> Contracts.Status - fast filtering when searching contracts by status
        // -> Users.FirebaseUuid - fast lookup of users by their Firebase UUID + unique constraint to prevent duplicates

        modelBuilder.Entity<Contract>().HasIndex(c => c.ClientId);
        modelBuilder.Entity<ServiceRequest>().HasIndex(sr => sr.ContractId);
        modelBuilder.Entity<Contract>().HasIndex(c => c.Status);
        modelBuilder.Entity<User>().HasIndex(u => u.FirebaseUuid).IsUnique();
    }
}
