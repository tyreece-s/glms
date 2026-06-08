using DotNetEnv;
using FirebaseAdmin;
using Google.Apis.Auth.OAuth2;
using GLMS.API.Data;
using GLMS.API.Patterns.Strategy;
using GLMS.API.Patterns.Validation;
using GLMS.API.Repositories;
using GLMS.API.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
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
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "GLMS API",
        Version = "v1",
        Description = "Global Logistics Management System REST API - PROG7311 POE Part 3 - ST10439074 - Tyreece S"
    });

    /* XML doc comments so Swagger renders summary/param/returns on each endpoint */
    var xmlFile = $"{System.Reflection.Assembly.GetExecutingAssembly().GetName().Name}.xml";
    var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
    if (File.Exists(xmlPath))
        c.IncludeXmlComments(xmlPath);

    /* JWT Bearer security —> exposes the Authorize button in Swagger UI (RicoSuter, 2023) */
    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Description = "JWT Bearer token. Paste the raw token — Swagger adds the 'Bearer ' prefix.",
        Name = "Authorization",
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT"
    });

    c.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" }
            },
            Array.Empty<string>()
        }
    });
});

// SQL Server via EF Core —> skipped in Testing environment where the test factory provides InMemory (AndriySvyryd, 2025)
if (!builder.Environment.IsEnvironment("Testing"))
{
    builder.Services.AddDbContext<GlmsDbContext>(options =>
        options.UseSqlServer(Environment.GetEnvironmentVariable("SqlServerConnection")
            ?? throw new InvalidOperationException("SqlServerConnection environment variable is not set in .env")));
}

/*
Firebase Admin SDK — initialised once at startup using a service account JSON (Firebase, 2024)
-> Skipped in Testing environment - GlmsApiFactory registers NoOpFirebaseAdminService instead
-> FIREBASE_SERVICE_ACCOUNT_JSON must contain the full JSON of the downloaded service account key in one line wrapped in ''
*/
if (!builder.Environment.IsEnvironment("Testing"))
{
    var serviceAccountJson = Environment.GetEnvironmentVariable("FIREBASE_SERVICE_ACCOUNT_JSON")
        ?? throw new InvalidOperationException("FIREBASE_SERVICE_ACCOUNT_JSON environment variable is not set in .env");

    /* CredentialFactory loads service account credentials (Google Cloud Documentation, 2026) */
    using var credStream = new MemoryStream(Encoding.UTF8.GetBytes(serviceAccountJson));
    FirebaseApp.Create(new AppOptions
    {
        Credential = CredentialFactory.FromStream<ServiceAccountCredential>(credStream).ToGoogleCredential()
    });

    builder.Services.AddHttpClient();
    builder.Services.AddSingleton<IFirebaseAdminService, FirebaseAdminService>();
}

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
                Encoding.UTF8.GetBytes(Environment.GetEnvironmentVariable("JWT_KEY")
                    ?? throw new InvalidOperationException("JWT_KEY environment variable is not set in .env")))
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

/* Apply any pending EF Core migrations on startup so the Docker container is self-contained */
if (!app.Environment.IsEnvironment("Testing"))
{
    using var scope = app.Services.CreateScope();
    scope.ServiceProvider.GetRequiredService<GlmsDbContext>().Database.Migrate();
}

/* Swagger available in all environments so manual testing works in Docker too */
app.UseSwagger();
app.UseSwaggerUI(c => c.SwaggerEndpoint("/swagger/v1/swagger.json", "GLMS API v1"));

if (!app.Environment.IsDevelopment())
    app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();
