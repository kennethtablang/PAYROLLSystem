using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using PAYROLLSystem.Server.Domain.Identity;

namespace PAYROLLSystem.Server.Data.Seed;

/// <summary>
/// One development account per role, so every role's view can actually be exercised
/// while building. Development only — never invoked in any other environment, and
/// the passwords are deliberately obvious rather than pretending to be secrets.
/// </summary>
public static class DemoUserSeeder
{
    public const string DemoPassword = "Demo!Payroll2026";

    public static async Task SeedAsync(IServiceProvider services, CancellationToken ct = default)
    {
        var users = services.GetRequiredService<UserManager<AppUser>>();
        var db = services.GetRequiredService<PayrollDbContext>();

        // Give the self-service account a real employee to be scoped to.
        var employee = await db.Employees
            .OrderBy(e => e.EmployeeNo)
            .FirstOrDefaultAsync(e => e.EmployeeNo == "EMP-0004", ct);

        var accounts = new (string UserName, string First, string Last, string Role, Guid? EmployeeId)[]
        {
            ("hr.officer", "Hazel", "Ocampo", AppRoles.HRManager, null),
            ("payroll.officer", "Paolo", "Rivera", AppRoles.PayrollOfficer, null),
            ("ramon.reyes", "Ramon", "Delos Reyes", AppRoles.Employee, employee?.Id)
        };

        foreach (var (userName, first, last, role, employeeId) in accounts)
        {
            if (await users.Users.AnyAsync(u => u.NormalizedUserName == userName.ToUpperInvariant(), ct))
            {
                continue;
            }

            var user = new AppUser
            {
                UserName = userName,
                Email = $"{userName}@example.com",
                EmailConfirmed = true,
                FirstName = first,
                LastName = last,
                EmployeeId = employeeId,
                CreatedOn = DateTimeOffset.UtcNow,
                MustChangePassword = false
            };

            var result = await users.CreateAsync(user, DemoPassword);

            if (result.Succeeded)
            {
                await users.AddToRoleAsync(user, role);
            }
        }
    }
}
