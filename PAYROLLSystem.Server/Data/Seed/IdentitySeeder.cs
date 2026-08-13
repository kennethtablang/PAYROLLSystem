using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using PAYROLLSystem.Server.Domain.Identity;

namespace PAYROLLSystem.Server.Data.Seed;

/// <summary>
/// Creates the four roles and the initial administrator.
///
/// The bootstrap password comes from configuration (<c>Seed:AdminPassword</c>). If it is
/// absent outside Development, seeding fails rather than falling back to a known value —
/// a default admin password left in place is how these systems get breached.
/// </summary>
public static class IdentitySeeder
{
    public const string DefaultAdminUserName = "admin";
    private const string DevelopmentAdminPassword = "ChangeMe!2026";

    public static async Task SeedAsync(
        IServiceProvider services,
        IConfiguration configuration,
        bool isDevelopment,
        CancellationToken ct = default)
    {
        var roleManager = services.GetRequiredService<RoleManager<AppRole>>();
        var userManager = services.GetRequiredService<UserManager<AppUser>>();
        var logger = services.GetRequiredService<ILoggerFactory>().CreateLogger(typeof(IdentitySeeder));

        foreach (var role in AppRoles.All)
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                await roleManager.CreateAsync(new AppRole
                {
                    Name = role,
                    Description = AppRoles.Descriptions[role]
                });
            }
        }

        if (await userManager.Users.AnyAsync(u => u.NormalizedUserName == DefaultAdminUserName.ToUpperInvariant(), ct))
        {
            return;
        }

        var password = configuration["Seed:AdminPassword"];

        if (string.IsNullOrWhiteSpace(password))
        {
            if (!isDevelopment)
            {
                throw new InvalidOperationException(
                    "No administrator exists and 'Seed:AdminPassword' is not configured. " +
                    "Set it via an environment variable or user-secrets before first run.");
            }

            password = DevelopmentAdminPassword;
        }

        var admin = new AppUser
        {
            UserName = DefaultAdminUserName,
            Email = "admin@example.com",
            EmailConfirmed = true,
            FirstName = "System",
            LastName = "Administrator",
            CreatedOn = DateTimeOffset.UtcNow,

            // Forces a change on first sign-in, so the bootstrap value is short-lived.
            MustChangePassword = true
        };

        var result = await userManager.CreateAsync(admin, password);

        if (!result.Succeeded)
        {
            var errors = string.Join("; ", result.Errors.Select(e => e.Description));
            throw new InvalidOperationException($"Could not create the administrator account: {errors}");
        }

        await userManager.AddToRoleAsync(admin, AppRoles.Admin);

        logger.LogWarning(
            "Created the initial administrator '{UserName}'. It must change its password on first sign-in.",
            DefaultAdminUserName);
    }
}
