using PAYROLLSystem.Server.Domain.Entities;

namespace PAYROLLSystem.Server.Domain.Identity;

/// <summary>
/// A refresh token, stored as a SHA-256 hash of the value handed to the client — so a
/// leaked database backup cannot be replayed as a live session.
///
/// Tokens rotate: redeeming one revokes it and issues a replacement. If a token that
/// was already redeemed is presented again, that indicates theft, and the whole
/// rotation chain for that user is revoked.
/// </summary>
public class RefreshToken : AuditableEntity
{
    public Guid UserId { get; set; }
    public AppUser User { get; set; } = null!;

    /// <summary>SHA-256 of the token value. The plaintext is never persisted.</summary>
    public string TokenHash { get; set; } = string.Empty;

    public DateTimeOffset ExpiresOn { get; set; }
    public DateTimeOffset? RevokedOn { get; set; }
    public string? RevokedReason { get; set; }

    /// <summary>Hash of the token issued when this one was redeemed, forming the rotation chain.</summary>
    public string? ReplacedByTokenHash { get; set; }

    public string? CreatedByIp { get; set; }
    public string? UserAgent { get; set; }

    public bool IsExpired => DateTimeOffset.UtcNow >= ExpiresOn;
    public bool IsRevoked => RevokedOn is not null;
    public bool IsActive => !IsRevoked && !IsExpired;
}
