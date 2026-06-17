using FinanceBilling.Infrastructure;
using FinanceBilling.Infrastructure.Identity;
using FinanceBilling.Web.Hubs;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using System;
using System.Globalization;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;

// Set default culture to en-IN for Indian Rupee formatting
var cultureInfo = new CultureInfo("en-IN");
CultureInfo.DefaultThreadCurrentCulture = cultureInfo;
CultureInfo.DefaultThreadCurrentUICulture = cultureInfo;

// Configure QuestPDF License globally
QuestPDF.Settings.License = QuestPDF.Infrastructure.LicenseType.Community;

var builder = WebApplication.CreateBuilder(args);

// Add services
builder.Services.AddControllersWithViews();
builder.Services.AddSignalR();

// Register Infrastructure Services
builder.Services.AddInfrastructure(builder.Configuration);

// Explicitly configure cookie settings for Identity redirects
builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.LogoutPath = "/Account/Logout";
    options.AccessDeniedPath = "/Account/AccessDenied";
});

var app = builder.Build();

// Run database seeding at startup
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    try
    {
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();
        var dbContext = services.GetRequiredService<FinanceBilling.Infrastructure.Data.FinanceDbContext>();
        
        // Ensure database schema is migrated on startup
        await dbContext.Database.MigrateAsync();
        
        // Wait synchronously since Program.cs top-level statements run synchronously by default (or we can use await)
        await RoleSeeder.SeedRolesAsync(roleManager, userManager);
        await IdentitySeeder.SeedAdminAsync(userManager, dbContext);
    }
    catch (Exception ex)
    {
        // Fail silently or log error
        Console.WriteLine($"Error seeding database: {ex.Message}");
    }
}

// Configure Middleware
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

// Authentication MUST be placed before Authorization
app.UseAuthentication();
app.UseAuthorization();

app.MapHub<NotificationHub>("/notificationHub");

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Dashboard}/{action=Index}/{id?}");

app.Run();