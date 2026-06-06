using DotNetEnv;
using GLMS.Web.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.IdentityModel.Tokens;
using System.Text;

Env.Load(); // load env vars from .env (tonerdo, 2024)

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews();

// IHttpContextAccessor lets BearerTokenHandler read the incoming cookie in DI (Microsoft, 2024)
builder.Services.AddHttpContextAccessor();

// Attaches glms_auth cookie as Authorization: Bearer header on all outgoing API calls (Microsoft, 2024)
builder.Services.AddTransient<BearerTokenHandler>();

var apiBaseUrl = Environment.GetEnvironmentVariable("ApiBaseUrl")
    ?? throw new InvalidOperationException("ApiBaseUrl environment variable is not set in .env");

// Typed HttpClient registrations -> each service gets its own named client (Microsoft, 2024)
builder.Services.AddHttpClient<IAuthService, AuthService>(c =>
    c.BaseAddress = new Uri(apiBaseUrl));

builder.Services.AddHttpClient<IClientService, ClientService>(c =>
    c.BaseAddress = new Uri(apiBaseUrl))
    .AddHttpMessageHandler<BearerTokenHandler>();

builder.Services.AddHttpClient<IContractService, ContractService>(c =>
    c.BaseAddress = new Uri(apiBaseUrl))
    .AddHttpMessageHandler<BearerTokenHandler>();

builder.Services.AddHttpClient<IServiceRequestService, ServiceRequestService>(c =>
    c.BaseAddress = new Uri(apiBaseUrl))
    .AddHttpMessageHandler<BearerTokenHandler>();

builder.Services.AddHttpClient<IUserService, UserService>(c =>
    c.BaseAddress = new Uri(apiBaseUrl))
    .AddHttpMessageHandler<BearerTokenHandler>();

// JWT Bearer —> reads from glms_auth cookie and populates User claims for role-based UI (damienbod, 2025)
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
            },
            OnForbidden = ctx =>
            {
                ctx.Response.Redirect("/Home/PageNotFound");
                return Task.CompletedTask;
            }
        };
    });

// All controllers require authentication unless marked [AllowAnonymous] (wadepickett, 2026)
builder.Services.AddAuthorization(options =>
{
    options.FallbackPolicy = new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build();
});

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseStatusCodePagesWithReExecute("/Home/PageNotFound");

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
