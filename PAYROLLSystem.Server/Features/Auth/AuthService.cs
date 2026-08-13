using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using PAYROLLSystem.Server.Data;
using PAYROLLSystem.Server.Domain.Identity;

namespace PAYROLLSystem.Server.Features.Auth;

public record AuthResult(
    bool Succeeded,
    string? Error = null,
    AuthResponse? Response = null,
    string? RefreshToken = null,
    DateTimeOffset? RefreshTokenExpiry = null);

public class AuthService
{
    private readonly UserManager<AppUser> _users;
    private readonly PayrollDbContext _db;
    private readonly ITokenService _tokens;
    private readonly TimeProvider _clock;
    private readonly ILogger<AuthService> _logger;

    public AuthService(
        UserManager<AppUser> users,
        PayrollDbContext db,
        ITokenService tokens,
        TimeProvider clock,
        ILogger<AuthService> logger)
    {
        _users = users;
        _db = db;
        _tokens = tokens;
        _clock = clock;
        _logger = logger;
    }

    /// <summary>Deliberately vague — never reveal whether it was the name or the password that was wrong.</summary>
    private const string InvalidCredentials = "Invalid username or password.";

    public async Task<AuthResult> LoginAsync(
        LoginRequest request, string? ip, string? userAgent, CancellationToken ct)
    {
        var user = await _users.Users
            .Include(u => u.Employee)
            .FirstOrDefaultAsync(u => u.NormalizedUserName == request.UserName.ToUpperInvariant(), ct);

        if (user is null)
        {
            // Spend comparable time to a real password check so a missing account
            // cannot be detected by response timing.
            _users.PasswordHasher.VerifyHashedPassword(new AppUser(), DummyHash, request.Password);
            _logger.LogWarning("Login attempt for unknown user {UserName} from {Ip}", request.UserName, ip);
            return new AuthResult(false, InvalidCredentials);
        }

        if (await _users.IsLockedOutAsync(user))
        {
            _logger.LogWarning("Login attempt on locked-out account {UserId} from {Ip}", user.Id, ip);
            return new AuthResult(false, "This account is temporarily locked. Try again later.");
        }

        if (!await _users.CheckPasswordAsync(user, request.Password))
        {
            await _users.AccessFailedAsync(user);
            _logger.LogWarning("Failed login for {UserId} from {Ip}", user.Id, ip);
            return new AuthResult(false, InvalidCredentials);
        }

        if (!user.IsActive)
        {
            return new AuthResult(false, "This account has been deactivated.");
        }

        await _users.ResetAccessFailedCountAsync(user);

        user.LastLoginOn = _clock.GetUtcNow();
        await _users.UpdateAsync(user);

        return await IssueTokensAsync(user, ip, userAgent, ct);
    }

    public async Task<AuthResult> RefreshAsync(
        string refreshToken, string? ip, string? userAgent, CancellationToken ct)
    {
        var hash = _tokens.HashRefreshToken(refreshToken);

        var stored = await _db.RefreshTokens
            .Include(t => t.User)
            .ThenInclude(u => u.Employee)
            .FirstOrDefaultAsync(t => t.TokenHash == hash, ct);

        if (stored is null)
        {
            return new AuthResult(false, "Invalid refresh token.");
        }

        // A token presented after it was already redeemed means the value leaked.
        // Revoke the whole chain rather than just refusing this one request.
        if (stored.IsRevoked)
        {
            _logger.LogWarning(
                "Reuse of a revoked refresh token for user {UserId} from {Ip} — revoking all sessions",
                stored.UserId, ip);

            await RevokeAllForUserAsync(stored.UserId, "Reuse of a revoked token detected", ct);
            return new AuthResult(false, "Invalid refresh token.");
        }

        if (stored.IsExpired)
        {
            return new AuthResult(false, "Session expired. Please sign in again.");
        }

        if (!stored.User.IsActive)
        {
            return new AuthResult(false, "This account has been deactivated.");
        }

        var result = await IssueTokensAsync(stored.User, ip, userAgent, ct);

        stored.RevokedOn = _clock.GetUtcNow();
        stored.RevokedReason = "Rotated";
        stored.ReplacedByTokenHash = result.RefreshToken is null
            ? null
            : _tokens.HashRefreshToken(result.RefreshToken);

        await _db.SaveChangesAsync(ct);

        return result;
    }

    public async Task LogoutAsync(string? refreshToken, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(refreshToken))
        {
            return;
        }

        var hash = _tokens.HashRefreshToken(refreshToken);
        var stored = await _db.RefreshTokens.FirstOrDefaultAsync(t => t.TokenHash == hash, ct);

        if (stored is { IsRevoked: false })
        {
            stored.RevokedOn = _clock.GetUtcNow();
            stored.RevokedReason = "Signed out";
            await _db.SaveChangesAsync(ct);
        }
    }

    public async Task<IdentityResult> ChangePasswordAsync(
        AppUser user, ChangePasswordRequest request, CancellationToken ct)
    {
        var result = await _users.ChangePasswordAsync(
            user, request.CurrentPassword, request.NewPassword);

        if (result.Succeeded)
        {
            user.MustChangePassword = false;
            await _users.UpdateAsync(user);

            // A password change ends every other session.
            await RevokeAllForUserAsync(user.Id, "Password changed", ct);
        }

        return result;
    }

    public async Task<UserProfileResponse> BuildProfileAsync(AppUser user)
    {
        var roles = await _users.GetRolesAsync(user);

        return new UserProfileResponse
        {
            Id = user.Id,
            UserName = user.UserName ?? string.Empty,
            FullName = user.FullName,
            Email = user.Email,
            EmployeeId = user.EmployeeId,
            EmployeeNo = user.Employee?.EmployeeNo,
            MustChangePassword = user.MustChangePassword,
            Roles = roles.ToArray()
        };
    }

    private async Task<AuthResult> IssueTokensAsync(
        AppUser user, string? ip, string? userAgent, CancellationToken ct)
    {
        var roles = await _users.GetRolesAsync(user);
        var accessToken = _tokens.CreateAccessToken(user, roles);
        var (refreshToken, refreshHash) = _tokens.CreateRefreshToken();
        var refreshExpiry = _tokens.RefreshTokenExpiry;

        _db.RefreshTokens.Add(new RefreshToken
        {
            UserId = user.Id,
            TokenHash = refreshHash,
            ExpiresOn = refreshExpiry,
            CreatedByIp = ip,
            UserAgent = Truncate(userAgent, 400)
        });

        await _db.SaveChangesAsync(ct);

        return new AuthResult(
            Succeeded: true,
            Response: new AuthResponse
            {
                AccessToken = accessToken,
                ExpiresOn = _tokens.AccessTokenExpiry,
                User = await BuildProfileAsync(user)
            },
            RefreshToken: refreshToken,
            RefreshTokenExpiry: refreshExpiry);
    }

    private async Task RevokeAllForUserAsync(Guid userId, string reason, CancellationToken ct)
    {
        var now = _clock.GetUtcNow();

        await _db.RefreshTokens
            .Where(t => t.UserId == userId && t.RevokedOn == null)
            .ExecuteUpdateAsync(
                s => s.SetProperty(t => t.RevokedOn, now)
                      .SetProperty(t => t.RevokedReason, reason),
                ct);
    }

    private static string? Truncate(string? value, int max) =>
        value is null || value.Length <= max ? value : value[..max];

    /// <summary>A real PBKDF2 hash, used only to burn equivalent time on unknown usernames.</summary>
    private const string DummyHash =
        "AQAAAAIAAYagAAAAEHxT1kUL0Zc0Cqk8s7gk9lqZ8Yb1eR5FzZlG3vI0nQ2Xy9pWc6hK4mJ7aB2dS1tPfw==";
}
