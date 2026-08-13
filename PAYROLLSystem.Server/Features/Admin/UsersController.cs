using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PAYROLLSystem.Server.Domain.Identity;

namespace PAYROLLSystem.Server.Features.Admin;

public record UserListItem
{
    public Guid Id { get; init; }
    public string UserName { get; init; } = string.Empty;
    public string FullName { get; init; } = string.Empty;
    public string? Email { get; init; }
    public string? EmployeeNo { get; init; }
    public bool IsActive { get; init; }
    public bool IsLockedOut { get; init; }
    public bool MustChangePassword { get; init; }
    public DateTimeOffset? LastLoginOn { get; init; }
    public IReadOnlyCollection<string> Roles { get; init; } = [];
}

[ApiController]
[Route("api/v1/users")]
[Authorize(Roles = AppRoles.Admin)]
public class UsersController : ControllerBase
{
    private readonly UserManager<AppUser> _users;

    public UsersController(UserManager<AppUser> users)
    {
        _users = users;
    }

    /// <summary>Accounts and their roles. Administrators only — this is the surface for managing access.</summary>
    [HttpGet]
    [ProducesResponseType<IReadOnlyCollection<UserListItem>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> List(CancellationToken ct)
    {
        var users = await _users.Users
            .Include(u => u.Employee)
            .OrderBy(u => u.UserName)
            .ToListAsync(ct);

        var now = DateTimeOffset.UtcNow;
        var items = new List<UserListItem>(users.Count);

        foreach (var user in users)
        {
            items.Add(new UserListItem
            {
                Id = user.Id,
                UserName = user.UserName ?? string.Empty,
                FullName = user.FullName,
                Email = user.Email,
                EmployeeNo = user.Employee?.EmployeeNo,
                IsActive = user.IsActive,
                IsLockedOut = user.LockoutEnd > now,
                MustChangePassword = user.MustChangePassword,
                LastLoginOn = user.LastLoginOn,
                Roles = (await _users.GetRolesAsync(user)).ToArray()
            });
        }

        return Ok(items);
    }
}
