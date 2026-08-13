using System.ComponentModel.DataAnnotations;

namespace PAYROLLSystem.Server.Features.Auth;

public class JwtOptions
{
    public const string SectionName = "Jwt";

    /// <summary>
    /// HMAC signing key. Must be at least 32 bytes for HS256. Supplied through
    /// configuration — an environment variable or user-secrets in production,
    /// never a value committed alongside the code.
    /// </summary>
    [Required, MinLength(32)]
    public string SigningKey { get; set; } = string.Empty;

    [Required]
    public string Issuer { get; set; } = "PayrollSystem";

    [Required]
    public string Audience { get; set; } = "PayrollSystem.Client";

    /// <summary>Short-lived by design; the refresh token carries the session.</summary>
    [Range(1, 120)]
    public int AccessTokenMinutes { get; set; } = 15;

    [Range(1, 90)]
    public int RefreshTokenDays { get; set; } = 7;
}
