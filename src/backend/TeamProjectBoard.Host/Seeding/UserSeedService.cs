using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Modules.Users.Domain.Entities;
using Modules.Users.Domain.Policies;
using TeamProjectBoard.Host.Logging;

namespace TeamProjectBoard.Host.Seeding;

/// <summary>
/// Creates the roles, their permissions and a development admin account.
/// </summary>
/// <remarks>
/// Required: without the roles, registration and every <c>users:*</c> policy fail. Runs on
/// every Development startup, so each step is idempotent.
/// </remarks>
internal sealed class UserSeedService(
    RoleManager<Role> roleManager,
    UserManager<User> userManager,
    IConfiguration configuration,
    ILogger<UserSeedService> logger)
{
    public async Task SeedAsync()
    {
        await SeedRolesAsync();
        await SeedAdminPermissionsAsync();
        await SeedDevelopmentAdminAsync();
    }

    private async Task SeedRolesAsync()
    {
        foreach (var roleName in SystemRoles.All)
        {
            if (await roleManager.RoleExistsAsync(roleName))
            {
                continue;
            }

            await roleManager.CreateAsync(new Role { Name = roleName });
            logger.RoleCreated(roleName);
        }
    }

    // Where "Admin can manage users" is decided: endpoints require the claims added here.
    private async Task SeedAdminPermissionsAsync()
    {
        var adminRole = await roleManager.FindByNameAsync(SystemRoles.Admin);
        if (adminRole is null)
        {
            return;
        }

        var existingClaims = await roleManager.GetClaimsAsync(adminRole);

        foreach (var permission in UserPolicyConsts.All)
        {
            // RequireClaim checks the type only; "true" is a placeholder.
            if (existingClaims.Any(claim => string.Equals(claim.Type, permission, StringComparison.Ordinal)))
            {
                continue;
            }

            await roleManager.AddClaimAsync(adminRole, new Claim(permission, "true"));
            logger.PermissionGranted(permission, SystemRoles.Admin);
        }
    }

    // No CancellationToken: the Identity methods used here don't take one.
    private async Task SeedDevelopmentAdminAsync()
    {
        var email = configuration["Seed:AdminEmail"];
        var password = configuration["Seed:AdminPassword"];

        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            logger.SeedAdminNotConfigured();
            return;
        }

        if (await userManager.FindByEmailAsync(email) is not null)
        {
            return;
        }

        var admin = new User
        {
            Id = Guid.NewGuid().ToString(),
            Email = email,
            UserName = email,
            DisplayName = "Development Admin",
            // Development only.
            EmailConfirmed = true
        };

        var createResult = await userManager.CreateAsync(admin, password);
        if (!createResult.Succeeded)
        {
            logger.SeedAdminCreationFailed(
                string.Join(", ", createResult.Errors.Select(error => error.Description)));

            return;
        }

        await userManager.AddToRoleAsync(admin, SystemRoles.Admin);

        logger.SeededDevelopmentAdmin(email);
    }
}
