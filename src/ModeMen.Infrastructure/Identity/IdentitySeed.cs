using Microsoft.AspNetCore.Identity;

namespace ModeMen.Infrastructure.Identity;

public static class IdentitySeed
{
    public const string RoleAdmin = "Admin";
    public const string RoleClient = "Client";

    public static async Task SeedRolesAsync(RoleManager<IdentityRole> roleManager)
    {
        foreach (var role in new[] { RoleAdmin, RoleClient })
        {
            if (!await roleManager.RoleExistsAsync(role))
                await roleManager.CreateAsync(new IdentityRole(role));
        }
    }
}

