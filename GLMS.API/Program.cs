using DotNetEnv;
using GLMS.API.Data;
using GLMS.API.Patterns.Strategy;
using GLMS.API.Patterns.Validation;
using GLMS.API.Repositories;
using GLMS.API.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.Text;

Env.Load(); // load env vars from .env (tonerdo, 2024)

var builder = WebApplication.CreateBuilder(args);

// REST API controllers — JsonStringEnumConverter so enum DTOs accept "Manager" not just 1 (gewarren, 2025)
// IgnoreCycles breaks the Contract -> Client -> Contracts -> Contract back-reference loop (gewarren, 2025)
builder.Services.AddControllers()
    .AddJsonOptions(o =>
    {
        o.JsonSerializerOptions.Converters.Add(new System.Text.Json.Serialization.JsonStringEnumConverter());
        o.JsonSerializerOptions.ReferenceHandler = System.Text.Json.Serialization.ReferenceHandler.IgnoreCycles;
    });

// Swagger / OpenAPI (RicoSuter, 2023)
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// SQL Server via EF Core (AndriySvyryd, 2025)
builder.Services.AddDbContext<GlmsDbContext>(options =>
    options.UseSqlServer(Environment.GetEnvironmentVariable("SqlServerConnection")
        ?? throw new InvalidOperationException("SqlServerConnection environment variable is not set in .env")));

// Memory cache
builder.Services.AddMemoryCache();

// Repositories
builder.Services.AddScoped<IClientRepository, ClientRepository>();
builder.Services.AddScoped<IContractRepository, ContractRepository>();
builder.Services.AddScoped<IServiceRequestRepository, ServiceRequestRepository>();
builder.Services.AddScoped<IUserRepository, UserRepository>();

// File storage
builder.Services.AddScoped<IFileStorageService, FileStorageService>();

// Strategy Pattern -> exchange rate providers
builder.Services.AddHttpClient<ExchangeRateApiProvider>();
builder.Services.AddScoped<IExchangeRateProvider>(sp =>
    new CachedExchangeRateProvider(
        sp.GetRequiredService<ExchangeRateApiProvider>(),
        sp.GetRequiredService<Microsoft.Extensions.Caching.Memory.IMemoryCache>(),
        sp.GetRequiredService<ILogger<CachedExchangeRateProvider>>()));

// Strategy Pattern -> currency conversion
builder.Services.AddScoped<ICurrencyConversionStrategy, UsdToZarStrategy>();
builder.Services.AddScoped<ICurrencyConversionStrategy, EurToZarStrategy>();
builder.Services.AddScoped<ICurrencyConversionStrategy, GbpToZarStrategy>();
builder.Services.AddScoped<ICurrencyConversionStrategy, CnyToZarStrategy>();
builder.Services.AddScoped<ICurrencyConversionStrategy, AedToZarStrategy>();

// Chain of Responsibility Pattern - contract status -> file validation -> cost validation
builder.Services.AddTransient<IValidationHandler, ContractStatusHandler>();
builder.Services.AddTransient<IValidationHandler, FileTypeHandler>();
builder.Services.AddTransient<IValidationHandler, CostValidationHandler>();

// Services
builder.Services.AddScoped<IClientService, ClientService>();
builder.Services.AddScoped<IContractService, ContractService>();
builder.Services.AddScoped<IServiceRequestService, ServiceRequestService>();
builder.Services.AddScoped<IUserService, UserService>();
builder.Services.AddScoped<IAuthService, AuthService>();

// JWT Bearer — validates Authorization: Bearer header only (no cookie, no redirect) (damienbod, 2025)
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = false,
            ValidateAudience = false,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(Environment.GetEnvironmentVariable("JWT_KEY")!))
        };
        /* API returns 401 JSON — no redirect to login page (wadepickett, 2026) */
    });

// Role-based authorization policies (wadepickett, 2026)
builder.Services.AddAuthorization(options =>
{
    /* Unauthenticated requests 401 on every endpoint unless [AllowAnonymous] */
    options.FallbackPolicy = new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build();

    /* Unassigned users are authenticated but no policy below includes them -> 403 on data endpoints */
    options.AddPolicy("AdminOnly", p => p.RequireRole("Admin"));
    options.AddPolicy("ManagerOrAbove", p => p.RequireRole("Admin", "Manager"));
    options.AddPolicy("SalesOrAbove", p => p.RequireRole("Admin", "Manager", "Sales"));
    options.AddPolicy("Assigned", p => p.RequireRole("Admin", "Manager", "Sales", "Client"));
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}
else
{
    app.UseHttpsRedirection();
}
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();
