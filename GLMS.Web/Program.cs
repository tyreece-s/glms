using DotNetEnv;
using GLMS.Web.Data;
using GLMS.Web.Patterns.Strategy;
using GLMS.Web.Patterns.Validation;
using GLMS.Web.Repositories;
using GLMS.Web.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.Text;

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

// Authentication setup using JWT and Firebase (Google, 2019) (Nuget.org, 2024) (damienbod, 2025)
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

        options.Events = new JwtBearerEvents
        {
            OnMessageReceived = ctx =>
            {
                ctx.Token = ctx.Request.Cookies["glms_auth"];
                return Task.CompletedTask;
            },
            OnChallenge = ctx =>
            {
                ctx.HandleResponse();
                ctx.Response.Redirect("/Auth/Login");
                return Task.CompletedTask;
            }
        };
    });

// Authorization setup - require authentication by default for all controllers (except those with [AllowAnonymous]) (wadepickett, 2026)
builder.Services.AddAuthorization(options =>
{
    options.FallbackPolicy = new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build();
});


var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();


app.Run();
