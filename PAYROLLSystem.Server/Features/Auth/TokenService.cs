using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using PAYROLLSystem.Server.Domain.Identity;

namespace PAYROLLSystem.Server.Features.Auth;

public interface ITokenService
{
    string CreateAccessToken(AppUser user, IEnumerable<string> roles);

    /// <summary>Returns the plaintext token to hand to the client and the hash to persist.</summary>
    (string Token, string Hash) CreateRefreshToken();

    string HashRefreshToken(string token);

    DateTimeOffset AccessTokenExpiry { get; }
    DateTimeOffset RefreshTokenExpiry { get; }
}

public class TokenService : ITokenService
{
    /// <summary>Employee this login is scoped to. Server-side authorisation reads this, never the request body.</summary>
    public const string EmployeeIdClaim = "employee_id";

    private readonly JwtOptions _options;
    private readonly TimeProvider _clock;

    public TokenService(IOptions<JwtOptions> options, TimeProvider clock)
    {
        _options = options.Value;
        _clock = clock;
    }

    public DateTimeOffset AccessTokenExpiry =>
        _clock.GetUtcNow().AddMinutes(_options.AccessTokenMinutes);

    public DateTimeOffset RefreshTokenExpiry =>
        _clock.GetUtcNow().AddDays(_options.RefreshTokenDays);

    public string CreateAccessToken(AppUser user, IEnumerable<string> roles)
    {
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new(JwtRegisteredClaimNames.Jti, Guid.CreateVersion7().ToString()),
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Name, user.UserName ?? string.Empty),
            new("full_name", user.FullName)
        };

        if (!string.IsNullOrWhiteSpace(user.Email))
        {
            claims.Add(new Claim(JwtRegisteredClaimNames.Email, user.Email));
        }

        if (user.EmployeeId is { } employeeId)
        {
            claims.Add(new Claim(EmployeeIdClaim, employeeId.ToString()));
        }

        claims.AddRange(roles.Select(role => new Claim(ClaimTypes.Role, role)));

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_options.SigningKey));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: _options.Issuer,
            audience: _options.Audience,
            claims: claims,
            notBefore: _clock.GetUtcNow().UtcDateTime,
            expires: AccessTokenExpiry.UtcDateTime,
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    public (string Token, string Hash) CreateRefreshToken()
    {
        var bytes = RandomNumberGenerator.GetBytes(64);
        var token = Convert.ToBase64String(bytes);
        return (token, HashRefreshToken(token));
    }

    /// <summary>
    /// Plain SHA-256 rather than a password hash: the token is 64 bytes of CSPRNG output,
    /// so it has no guessable structure for a slow hash to protect against, and refresh
    /// happens often enough that the cost would be felt.
    /// </summary>
    public string HashRefreshToken(string token)
    {
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(token));
        return Convert.ToHexString(hash);
    }
}
