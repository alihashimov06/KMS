using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using KMS.Infrastructure.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace KMS.Api.Auth;

[ApiController]
[Route("api/v1/auth")]
[Consumes("application/json")]
[EnableRateLimiting("password")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class PasswordsController(PasswordUpdates updates, RecoveryDelivery delivery) : ControllerBase
{
    [HttpPost("change-password"), Authorize]
    public async Task<IActionResult> Change(ChangePasswordRequest request, CancellationToken ct)
    {
        var id = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        if (!await updates.ChangeAsync(id, request.CurrentPassword, request.NewPassword, ct))
            return Problem(statusCode: 400, title: "Password change failed.");
        Response.Cookies.Delete(SessionCookie.Name, SessionCookie.Options());
        return NoContent();
    }

    [HttpPost("forgot-password"), AllowAnonymous]
    public IActionResult Forgot(ForgotPasswordRequest request) =>
        delivery.TryQueue(request.Email) ? Accepted() : Problem(statusCode: 503);

    [HttpPost("reset-password"), AllowAnonymous]
    public async Task<IActionResult> Reset(ResetPasswordRequest request, CancellationToken ct)
    {
        if (!await updates.ResetAsync(request.Email, request.Token, request.NewPassword, ct))
            return Problem(statusCode: 400, title: "Password reset failed.");
        return NoContent();
    }
}

public sealed record ChangePasswordRequest([Required, MaxLength(1024)] string CurrentPassword,
    [Required, MaxLength(1024)] string NewPassword);
public sealed record ForgotPasswordRequest([Required, EmailAddress, MaxLength(256)] string Email);
public sealed record ResetPasswordRequest([Required, EmailAddress, MaxLength(256)] string Email,
    [Required, MaxLength(2048)] string Token, [Required, MaxLength(1024)] string NewPassword);
