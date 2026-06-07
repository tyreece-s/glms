using GLMS.API.Data;
using GLMS.API.Patterns.Strategy;
using GLMS.API.Services;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace GLMS.Tests.Integration;

/*
Integration tests verify the full application stack 
—> routing, middleware, auth, and business logic by spinning up the real application in-memory 
and sending genuine HTTP requests without a live server or database.
(tdykstra, 2025c)(Openclassrooms.com, 2017)

GlmsApiFactory:
-> Runs GLMS.API in-memory for xUnit integration tests via WebApplicationFactory (tdykstra, 2025c)
-> Sets environment to "Testing" so Program.cs skips its SQL Server registration
-> Adds EF Core InMemory database into the empty slot left by Program.cs
-> Replaces ExchangeRateApiProvider (live HTTP) with FixedRateExchangeProvider (fixed rate)
-> Sets JWT_KEY env var so the API's JWT validation middleware can build its signing key
*/

public class GlmsApiFactory : WebApplicationFactory<Program>
{
    // Fixed key used by both the factory (for JWT signing config) and test helpers (for minting tokens)
    public const string TestJwtKey = "glms-test-jwt-signing-key-that-is-long-enough-for-hmac256!";

    // Unique DB name per factory instance so parallel test collections stay isolated
    private readonly string _dbName = $"GlmsTestDb_{Guid.NewGuid()}";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        // Set before Program.cs runs because JWT validation reads it at startup
        Environment.SetEnvironmentVariable("JWT_KEY", TestJwtKey);

        // "Testing" tells Program.cs to skip AddDbContext<GlmsDbContext> so only one provider is ever registered
        builder.UseEnvironment("Testing");

        builder.ConfigureServices(services =>
        {
            // Program.cs left the DbContext slot empty in Testing mode —> fill it with InMemory
            services.AddDbContext<GlmsDbContext>(options =>
                options.UseInMemoryDatabase(_dbName));

            // Remove the live exchange-rate provider and replace with a fixed-rate version
            services.RemoveAll<IExchangeRateProvider>();
            services.AddScoped<IExchangeRateProvider, FixedRateExchangeProvider>();

            // Program.cs skips IFirebaseAdminService in Testing mode —> register a no-op so DI resolves correctly
            services.AddSingleton<IFirebaseAdminService, NoOpFirebaseAdminService>();
        });
    }
}

/* Returns a fixed ZAR rate regardless of currency pair —> isolates tests from live API */
internal sealed class FixedRateExchangeProvider : IExchangeRateProvider
{
    public Task<decimal> GetRateAsync(string from, string to) => Task.FromResult(18.50m);
}

/* No-op Firebase service —> no Firebase account initialised in Testing env */
internal sealed class NoOpFirebaseAdminService : IFirebaseAdminService
{
    public Task<string> CreateUserAsync(string email, string password) =>
        Task.FromResult($"test-uid-{Guid.NewGuid()}");

    /* Sign-in is never reached in integration tests (model validation returns 400 first) */
    public Task<string> SignInAsync(string email, string password) =>
        throw new InvalidOperationException("Firebase sign-in is not available in the Testing environment.");

    public Task DeleteUserAsync(string uid) => Task.CompletedTask;
}
