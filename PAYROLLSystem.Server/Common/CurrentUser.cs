using System.Security.Claims;
using PAYROLLSystem.Server.Domain.Identity;
using PAYROLLSystem.Server.Features.Auth;

namespace PAYROLLSystem.Server.Common;

/// <summary>
/// The authenticated caller, resolved from the validated token. Employee-scoped
/// queries filter on <see cref="EmployeeId"/> from here — never on an id supplied
/// in the request, which the caller controls.
/// </summary>
public interface ICurrentUser
{
    Guid? UserId { get; }
    Guid? EmployeeId { get; }
    string? UserName { get; }
    bool IsAuthenticated { get; }
    IReadOnlyCollection<string> Roles { get; }

    bool IsInRole(string role);

    /// <summary>True when the caller may see any employee's data, rather than only their own.</summary>
    bool CanAccessAllEmployees { get; }
}

public class CurrentUser : ICurrentUser
{
    private readonly ClaimsPrincipal? _principal;

    public CurrentUser(IHttpContextAccessor accessor)
    {
        _principal = accessor.HttpContext?.User;
    }

    public bool IsAuthenticated => _principal?.Identity?.IsAuthenticated ?? false;

    public Guid? UserId =>
        Guid.TryParse(_principal?.FindFirstValue(ClaimTypes.NameIdentifier), out var id)
            ? id
            : null;

    public Guid? EmployeeId =>
        Guid.TryParse(_principal?.FindFirstValue(TokenService.EmployeeIdClaim), out var id)
            ? id
            : null;

    public string? UserName => _principal?.FindFirstValue(ClaimTypes.Name);

    public IReadOnlyCollection<string> Roles =>
        _principal?.FindAll(ClaimTypes.Role).Select(c => c.Value).ToArray() ?? [];

    public bool IsInRole(string role) => _principal?.IsInRole(role) ?? false;

    public bool CanAccessAllEmployees =>
        IsInRole(AppRoles.Admin)
        || IsInRole(AppRoles.HRManager)
        || IsInRole(AppRoles.PayrollOfficer);
}
