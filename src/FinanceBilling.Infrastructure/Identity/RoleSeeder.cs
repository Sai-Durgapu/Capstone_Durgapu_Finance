using Microsoft.AspNetCore.Identity;
using System.Threading.Tasks;

namespace FinanceBilling.Infrastructure.Identity;

public static class RoleSeeder
{
    public static async Task SeedRolesAsync(RoleManager<IdentityRole> roleManager, UserManager<ApplicationUser> userManager)
    {
        string[] roles =
        {
            "Admin",
            "Manager",
            "Accountant",
            "Customer"
        };

        foreach (var role in roles)
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                await roleManager.CreateAsync(
                    new IdentityRole(role));
            }
        }

        // Migrate "User" role to "Customer"
        if (await roleManager.RoleExistsAsync("User"))
        {
            var userRole = await roleManager.FindByNameAsync("User");
            if (userRole != null)
            {
                var usersInRole = await userManager.GetUsersInRoleAsync("User");
                foreach (var user in usersInRole)
                {
                    if (!await userManager.IsInRoleAsync(user, "Customer"))
                    {
                        await userManager.AddToRoleAsync(user, "Customer");
                    }
                    await userManager.RemoveFromRoleAsync(user, "User");
                }
                await roleManager.DeleteAsync(userRole);
            }
        }
    }
}