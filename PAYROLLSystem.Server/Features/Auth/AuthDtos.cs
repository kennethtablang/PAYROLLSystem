using System.ComponentModel.DataAnnotations;

namespace PAYROLLSystem.Server.Features.Auth;

public record LoginRequest
{
    [Required]
    public string UserName { get; init; } = string.Empty;

    [Required]
    public string Password { get; init; } = string.Empty;
}

public record ChangePasswordRequest
{
    [Required]
    public string CurrentPassword { get; init; } = string.Empty;

    [Required, MinLength(10)]
    public string NewPassword { get; init; } = string.Empty;
}

/// <summary>
/// The refresh token is not in this payload — it travels only in an HttpOnly cookie,
/// so page scripts cannot read it.
/// </summary>
public record AuthResponse
{
    public string AccessToken { get; init; } = string.Empty;
    public DateTimeOffset ExpiresOn { get; init; }
    public UserProfileResponse User { get; init; } = null!;
}

public record UserProfileResponse
{
    public Guid Id { get; init; }
    public string UserName { get; init; } = string.Empty;
    public string FullName { get; init; } = string.Empty;
    public string? Email { get; init; }
    public Guid? EmployeeId { get; init; }
    public string? EmployeeNo { get; init; }
    public bool MustChangePassword { get; init; }
    public IReadOnlyCollection<string> Roles { get; init; } = [];
}
