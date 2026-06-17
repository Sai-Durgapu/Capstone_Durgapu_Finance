using FinanceBilling.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using System.Threading.Tasks;
using FinanceBilling.Infrastructure.Data;
using FinanceBilling.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace FinanceBilling.Infrastructure.Identity;

public static class IdentitySeeder
{
    public static async Task SeedAdminAsync(UserManager<ApplicationUser> userManager, FinanceDbContext? dbContext = null)
    {
        // 1. Seed Admin
        var adminEmail = "admin@finance.com";
        var adminUser = await userManager.FindByEmailAsync(adminEmail);
        if (adminUser == null)
        {
            adminUser = new ApplicationUser
            {
                UserName = adminEmail,
                Email = adminEmail,
                FullName = "System Administrator"
            };

            await userManager.CreateAsync(adminUser, "Admin@123");
            await userManager.AddToRoleAsync(adminUser, "Admin");
        }

        // 2. Seed Manager
        var managerEmail = "manager@finance.com";
        var managerUser = await userManager.FindByEmailAsync(managerEmail);
        if (managerUser == null)
        {
            managerUser = new ApplicationUser
            {
                UserName = managerEmail,
                Email = managerEmail,
                FullName = "Finance Manager"
            };

            await userManager.CreateAsync(managerUser, "Manager@123");
            await userManager.AddToRoleAsync(managerUser, "Manager");
        }

        // 3. Seed Accountant
        var accountantEmail = "accountant@finance.com";
        var accountantUser = await userManager.FindByEmailAsync(accountantEmail);
        if (accountantUser == null)
        {
            accountantUser = new ApplicationUser
            {
                UserName = accountantEmail,
                Email = accountantEmail,
                FullName = "Billing Accountant"
            };

            await userManager.CreateAsync(accountantUser, "Accountant@123");
            await userManager.AddToRoleAsync(accountantUser, "Accountant");
        }

        // 4. Seed Customer
        var customerEmail = "customer@gmail.com";
        var customerUser = await userManager.FindByEmailAsync(customerEmail);
        if (customerUser == null)
        {
            customerUser = new ApplicationUser
            {
                UserName = customerEmail,
                Email = customerEmail,
                FullName = "Retail Customer",
                IsActive = true
            };

            await userManager.CreateAsync(customerUser, "Customer@123");
            await userManager.AddToRoleAsync(customerUser, "Customer");
        }

        // Seed corresponding Customer profile if it doesn't exist
        if (dbContext != null)
        {
            var customerProfile = await dbContext.Customers
                .FirstOrDefaultAsync(c => !c.IsDeleted && c.Email == customerEmail);
            if (customerProfile == null)
            {
                customerProfile = new Customer
                {
                    CustomerCode = "CUST-SEED-001",
                    Name = "Retail Customer",
                    Email = customerEmail,
                    Phone = "1234567890",
                    Address = "Seed Location",
                    CreatedDate = System.DateTime.UtcNow,
                    IsDeleted = false
                };
                dbContext.Customers.Add(customerProfile);
                await dbContext.SaveChangesAsync();
            }
        }
    }
}