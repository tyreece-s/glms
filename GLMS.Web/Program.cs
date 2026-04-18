using DotNetEnv;
using GLMS.Web.Data;
using Microsoft.EntityFrameworkCore;

Env.Load(); // Load environment variables from .env

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();

// Sql Server Connection (AndriySvyryd, 2025)
builder.Services.AddDbContext<GlmsDbContext>(options =>
    options.UseSqlServer(Environment.GetEnvironmentVariable("SqlServerConnection")
        ?? throw new InvalidOperationException("SqlServerConnection environment variable is not set in .env")));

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
