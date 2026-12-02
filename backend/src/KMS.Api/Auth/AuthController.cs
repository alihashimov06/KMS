using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using KMS.Application.Identity;
using KMS.Infrastructure.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace KMS.Api.Auth;

[ApiController]
[Route("api/v1/auth")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class AuthController(PasswordLogin login, RefreshSessions sessions, AccessTokens tokens) : ControllerBase
{
    [HttpPost("login"), AllowAnonymous, EnableRateLimiting("login")]
    [Consumes("application/json")]
    public async Task<ActionResult<TokenResponse>> Login(LoginRequest request, CancellationToken ct)
    {
        var grant = await login.AuthenticateAsync(request.Email, request.Password, ct);
        return grant is null ? Unauthorized() : await IssueAsync(grant);
    }

    [HttpPost("refresh"), AllowAnonymous, EnableRateLimiting("session")]
    public async Task<ActionResult<TokenResponse>> Refresh(CancellationToken ct)
    {
        if (!SessionCookie.HasCsrfHeader(Request)) return Problem(statusCode: 403);
        var secret = Request.Cookies[SessionCookie.Name];
        var grant = secret is null ? null : await sessions.RotateAsync(secret, ct);
        if (grant is not null) return await IssueAsync(grant);
        Response.Cookies.Delete(SessionCookie.Name, SessionCookie.Options());
        return Unauthorized();
    }

    [HttpPost("logout"), AllowAnonymous, EnableRateLimiting("session")]
    public async Task<IActionResult> Logout(CancellationToken ct)
    {
        if (!SessionCookie.HasCsrfHeader(Request)) return Problem(statusCode: 403);
        if (Request.Cookies[SessionCookie.Name] is string secret) await sessions.RevokeAsync(secret, ct);
        Response.Cookies.Delete(SessionCookie.Name, SessionCookie.Options());
        return NoContent();
    }

    private async Task<ActionResult<TokenResponse>> IssueAsync(SessionGrant grant)
    {
        var access = await tokens.IssueAsync(grant.User, grant.SessionId);
        Response.Cookies.Append(SessionCookie.Name, grant.Secret, SessionCookie.Options(grant.ExpiresAt));
        return Ok(access);
    }

    [HttpGet("me"), Authorize(Policy = AccountAccess.ProfileRead)]
    public ActionResult<ProfileResponse> Me() =>
        Ok(new ProfileResponse(User.FindFirstValue(ClaimTypes.NameIdentifier)!, User.Identity!.Name!,
            User.FindAll(ClaimTypes.Role).Select(c => c.Value).ToArray()));
}

public sealed record LoginRequest([Required, EmailAddress, MaxLength(256)] string Email,
    [Required, MaxLength(1024)] string Password);
public sealed record ProfileResponse(string Id, string UserName, string[] Roles);
