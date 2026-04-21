using DotNetEnv;
using GLMS.Web.Data;
using GLMS.Web.Patterns.Strategy;
using GLMS.Web.Patterns.Validation;
using GLMS.Web.Repositories;
using GLMS.Web.Services;
using Microsoft.EntityFrameworkCore;

Env.Load(); // load env vars from .env (tonerdo, 2024)

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

// MVC setup
builder.Services.AddControllersWithViews();

// Sql Server Connection (AndriySvyryd, 2025)
builder.Services.AddDbContext<GlmsDbContext>(options =>
    options.UseSqlServer(Environment.GetEnvironmentVariable("SqlServerConnection")
        ?? throw new InvalidOperationException("SqlServerConnection environment variable is not set in .env")));

// Memory cache
builder.Services.AddMemoryCache();

// Repositories
builder.Services.AddScoped<IClientRepository, ClientRepository>();
builder.Services.AddScoped<IContractRepository, ContractRepository>();
builder.Services.AddScoped<IServiceRequestRepository, ServiceRequestRepository>();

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

// Chain of Responsibility Pattern - contract status -> file validation -> cost validation
builder.Services.AddTransient<IValidationHandler, ContractStatusHandler>();
builder.Services.AddTransient<IValidationHandler, FileTypeHandler>();
builder.Services.AddTransient<IValidationHandler, CostValidationHandler>();

// Services
builder.Services.AddScoped<IClientService, ClientService>();
builder.Services.AddScoped<IContractService, ContractService>();
builder.Services.AddScoped<IServiceRequestService, ServiceRequestService>();


var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();


app.Run();
