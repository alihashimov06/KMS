using System.Security.Claims;
using System.ComponentModel.DataAnnotations;
using KMS.Application.Academic;
using KMS.Application.Notifications;
using KMS.Infrastructure.Notifications;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace KMS.Api.Notifications;

[ApiController, Route("api/v1/notifications"), Authorize]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class NotificationsController(NotificationInbox inbox) : ControllerBase
{
    private Guid Actor => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    [HttpGet("recipients"), Authorize(Roles = "DepartmentHead")]
    public Task<List<NoticeRecipient>> Recipients(CancellationToken ct) => inbox.Choices(Actor, ct);

    [HttpPost("send"), Authorize(Roles = "DepartmentHead")]
    public async Task<IActionResult> Send(Announcement request, CancellationToken ct)
    {
        if (request.All == (request.RecipientIds.Length > 0)) return BadRequest();
        var count = await inbox.Send(Actor, request.All, request.RecipientIds, request.Message, ct);
        return count == null ? BadRequest() : Ok(new { sent = count });
    }

    [HttpGet]
    public Task<CalendarPage<NotificationInfo>> List([FromQuery] CalendarPaging paging, [FromQuery] bool unreadOnly,
        CancellationToken ct) => inbox.List(Actor, paging, unreadOnly, ct);

    [HttpPut("{id:guid}/read")]
    public async Task<IActionResult> Read(Guid id, CancellationToken ct) =>
        await inbox.MarkRead(Actor, id, ct) ? NoContent() : NotFound();
}

public sealed record Announcement(bool All, [Required] Guid[] RecipientIds, [Required, MaxLength(512)] string Message);
