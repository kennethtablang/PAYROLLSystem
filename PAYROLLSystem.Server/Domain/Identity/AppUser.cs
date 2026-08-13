using Microsoft.AspNetCore.Identity;
using PAYROLLSystem.Server.Domain.Entities;

namespace PAYROLLSystem.Server.Domain.Identity;

public class AppUser : IdentityUser<Guid>
{
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;

    public string FullName => $"{FirstName} {LastName}".Trim();

    /// <summary>
    /// Set for self-service accounts. Every employee-scoped query is filtered by the
    /// employee this resolves to — the client never supplies its own employee id.
    /// </summary>
    public Guid? EmployeeId { get; set; }
    public Employee? Employee { get; set; }

    public bool IsActive { get; set; } = true;

    /// <summary>Forces a password change on next login (e.g. after an admin reset).</summary>
    public bool MustChangePassword { get; set; }

    public DateTimeOffset? LastLoginOn { get; set; }
    public DateTimeOffset CreatedOn { get; set; }

    public ICollection<RefreshToken> RefreshTokens { get; set; } = [];
}

public class AppRole : IdentityRole<Guid>
{
    public string? Description { get; set; }
}
