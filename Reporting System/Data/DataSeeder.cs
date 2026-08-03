using Microsoft.AspNetCore.Identity;
using Reporting_System.Data.Entities;

namespace Reporting_System.Data;

// Seeds the three roles and one Admin account on startup, idempotently.
// The Admin account is never self-registered — it's the developer's own account.
public static class DataSeeder
{
    public static async Task SeedAsync(IServiceProvider services, IConfiguration config)
    {
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole<Guid>>>();
        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();

        foreach (var role in new[] { Roles.Admin, Roles.CompanyMaster, Roles.CompanySubaccount })
        {
            if (!await roleManager.RoleExistsAsync(role))
                await roleManager.CreateAsync(new IdentityRole<Guid>(role));
        }

        var adminEmail = config["Admin:Email"] ?? "admin@reportingsystem.local";
        var adminPassword = config["Admin:Password"] ?? "Admin@12345";

        if (await userManager.FindByEmailAsync(adminEmail) == null)
        {
            var admin = new ApplicationUser
            {
                UserName = adminEmail,
                Email = adminEmail,
                DisplayName = "System Admin",
                EmailConfirmed = true,
                CompanyId = null
            };

            var result = await userManager.CreateAsync(admin, adminPassword);
            if (result.Succeeded)
                await userManager.AddToRoleAsync(admin, Roles.Admin);
        }
    }
}
