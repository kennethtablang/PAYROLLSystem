using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using PAYROLLSystem.Server.Common;
using PAYROLLSystem.Server.Domain.Identity;

namespace PAYROLLSystem.Server.Features.Auth;

[ApiController]
[Route("api/v1/auth")]
public class AuthController : ControllerBase
{
    /// <summary>
    /// Name of the HttpOnly cookie carrying the refresh token. It is never readable
    /// from JavaScript, so an XSS flaw cannot exfiltrate a long-lived session.
    /// </summary>
    private const string RefreshCookieName = "payroll_rt";

    private readonly AuthService _auth;
    private readonly UserManager<AppUser> _users;
    private readonly ICurrentUser _currentUser;

    public AuthController(AuthService auth, UserManager<AppUser> users, ICurrentUser currentUser)
    {
        _auth = auth;
        _users = users;
        _currentUser = currentUser;
    }

    [HttpPost("login")]
    [AllowAnonymous]
    [EnableRateLimiting("auth")]
    [ProducesResponseType<AuthResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Login(LoginRequest request, CancellationToken ct)
    {
        var result = await _auth.LoginAsync(request, ClientIp, UserAgent, ct);

        if (!result.Succeeded)
        {
            return Problem(detail: result.Error, statusCode: StatusCodes.Status401Unauthorized);
        }

        SetRefreshCookie(result.RefreshToken!, result.RefreshTokenExpiry!.Value);
        return Ok(result.Response);
    }

    [HttpPost("refresh")]
    [AllowAnonymous]
    [EnableRateLimiting("auth")]
    public async Task<IActionResult> Refresh(CancellationToken ct)
    {
        var refreshToken = Request.Cookies[RefreshCookieName];

        if (string.IsNullOrWhiteSpace(refreshToken))
        {
            return Problem(
                detail: "No refresh token supplied.",
                statusCode: StatusCodes.Status401Unauthorized);
        }

        var result = await _auth.RefreshAsync(refreshToken, ClientIp, UserAgent, ct);

        if (!result.Succeeded)
        {
            ClearRefreshCookie();
            return Problem(detail: result.Error, statusCode: StatusCodes.Status401Unauthorized);
        }

        SetRefreshCookie(result.RefreshToken!, result.RefreshTokenExpiry!.Value);
        return Ok(result.Response);
    }

    [HttpPost("logout")]
    [AllowAnonymous]
    public async Task<IActionResult> Logout(CancellationToken ct)
    {
        await _auth.LogoutAsync(Request.Cookies[RefreshCookieName], ct);
        ClearRefreshCookie();
        return NoContent();
    }

    [HttpGet("me")]
    [Authorize]
    [ProducesResponseType<UserProfileResponse>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Me(CancellationToken ct)
    {
        var user = await CurrentUserEntityAsync(ct);
        return user is null ? Unauthorized() : Ok(await _auth.BuildProfileAsync(user));
    }

    [HttpPost("change-password")]
    [Authorize]
    public async Task<IActionResult> ChangePassword(ChangePasswordRequest request, CancellationToken ct)
    {
        var user = await CurrentUserEntityAsync(ct);

        if (user is null)
        {
            return Unauthorized();
        }

        var result = await _auth.ChangePasswordAsync(user, request, ct);

        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(error.Code, error.Description);
            }

            return ValidationProblem(ModelState);
        }

        // Every session ended, including this one.
        ClearRefreshCookie();
        return NoContent();
    }

    // ---- helpers ---------------------------------------------------------

    private Task<AppUser?> CurrentUserEntityAsync(CancellationToken ct) =>
        _users.Users
            .Include(u => u.Employee)
            .FirstOrDefaultAsync(u => u.Id == _currentUser.UserId, ct);

    private string? ClientIp => HttpContext.Connection.RemoteIpAddress?.ToString();

    private string? UserAgent => Request.Headers.UserAgent.ToString() is { Length: > 0 } ua
        ? ua
        : null;

    private void SetRefreshCookie(string token, DateTimeOffset expiresOn) =>
        Response.Cookies.Append(RefreshCookieName, token, new CookieOptions
        {
            HttpOnly = true,
            Secure = true,
            SameSite = SameSiteMode.Strict,
            Expires = expiresOn,

            // Scoped to the refresh and logout endpoints, so the token is not
            // attached to every ordinary API call.
            Path = "/api/v1/auth"
        });

    private void ClearRefreshCookie() =>
        Response.Cookies.Delete(RefreshCookieName, new CookieOptions
        {
            HttpOnly = true,
            Secure = true,
            SameSite = SameSiteMode.Strict,
            Path = "/api/v1/auth"
        });
}
