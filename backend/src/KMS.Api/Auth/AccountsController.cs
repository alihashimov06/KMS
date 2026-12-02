using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using KMS.Application.Identity;
using KMS.Infrastructure.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace KMS.Api.Auth;

[ApiController]
[Route("api/v1/accounts")]
[Authorize(Roles = AccountAccess.SuperAdmin)]
public sealed class AccountsController(AccountAdministration accounts) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Create(CreateAccountRequest request, CancellationToken ct)
    {
        var result = await accounts.SaveAsync(ActorId, null, request.Email, request.DepartmentId, request.Role, true, ct);
        return result.Result == AccountResult.Saved ? StatusCode(201, new { id = result.Id }) : Error(result.Result);
    }

    [HttpPut("{id:guid}/access")]
    public async Task<IActionResult> Update(Guid id, AccountAccessRequest request, CancellationToken ct)
    {
        var result = await accounts.SaveAsync(ActorId, id, null, request.DepartmentId, request.Role, request.IsActive, ct);
        return result.Result == AccountResult.Saved ? NoContent() : Error(result.Result);
    }

    private Guid ActorId => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
    private IActionResult Error(AccountResult result) => Problem(statusCode: result switch
    {
        AccountResult.Missing => 404, AccountResult.Conflict => 409, _ => 400
    });
}

public sealed record CreateAccountRequest([Required, EmailAddress, MaxLength(256)] string Email,
    Guid DepartmentId, [Required] string Role);
public sealed record AccountAccessRequest(Guid DepartmentId, [Required] string Role,
    [property: System.Text.Json.Serialization.JsonRequired] bool IsActive);
