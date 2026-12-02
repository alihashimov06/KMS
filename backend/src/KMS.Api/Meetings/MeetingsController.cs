using System.Security.Claims;
using KMS.Application.Academic;
using KMS.Application.Identity;
using KMS.Application.Meetings;
using KMS.Infrastructure.Meetings;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace KMS.Api.Meetings;

[ApiController, Authorize, Route("api/v1/meetings")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class MeetingsController(MeetingService meetings) : ControllerBase
{
    private const string Editors = AccountAccess.SuperAdmin + ",DepartmentHead,DepartmentSecretary";
    private MeetingAccess Access
    {
        get
        {
            var admin = User.IsInRole(AccountAccess.SuperAdmin);
            return new(Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!), admin,
                admin || User.IsInRole("DepartmentHead") || User.IsInRole("DepartmentSecretary"));
        }
    }

    [HttpGet]
    public Task<CalendarPage<MeetingSummary>> List([FromQuery] Guid? departmentId, [FromQuery] CalendarPaging paging, CancellationToken ct) =>
        meetings.List(Access, departmentId, paging, ct);

    [HttpGet("eligible-participants"), Authorize(Roles = Editors)]
    public Task<List<KMS.Application.Tasks.TaskAssignee>> EligibleParticipants([FromServices] KMS.Infrastructure.Tasks.DepartmentTasks directory,
        [FromQuery] Guid departmentId, CancellationToken ct) =>
        directory.Assignees(new(Access.Actor, Access.Admin, Access.Editor), departmentId, ct);

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<MeetingDetails>> Get(Guid id, CancellationToken ct)
    {
        var details = await meetings.Get(Access, id, ct);
        return details is null ? NotFound() : Ok(details);
    }

    [HttpPost, Authorize(Roles = Editors)]
    public async Task<IActionResult> Create(CreateMeeting input, CancellationToken ct)
    {
        var id = Guid.NewGuid();
        var result = await meetings.Create(Access, id, input, ct);
        return result == MeetingResult.Saved ? CreatedAtAction(nameof(Get), new { id }, new { id }) : Result(result);
    }

    [HttpPut("{id:guid}/agenda"), Authorize(Roles = Editors)]
    public async Task<IActionResult> Agenda(Guid id, AgendaInput input, CancellationToken ct) =>
        Result(await meetings.Agenda(Access, id, input, ct));

    [HttpPut("{id:guid}/participants"), Authorize(Roles = Editors)]
    public async Task<IActionResult> Participants(Guid id, ParticipantsInput input, CancellationToken ct) =>
        Result(await meetings.Participants(Access, id, input, ct));

    [HttpPut("{id:guid}/minutes"), Authorize(Roles = Editors)]
    public async Task<IActionResult> Minutes(Guid id, MinutesInput input, CancellationToken ct) =>
        Result(await meetings.Minutes(Access, id, input, ct));

    [HttpPost("{id:guid}/decisions"), Authorize(Roles = Editors)]
    public async Task<IActionResult> CreateDecision(Guid id, DecisionInput input, CancellationToken ct)
    {
        var decisionId = Guid.NewGuid();
        var result = await meetings.Decision(Access, id, decisionId, input, true, ct);
        return result == MeetingResult.Saved ? StatusCode(201, new { id = decisionId }) : Result(result);
    }

    [HttpPut("{id:guid}/decisions/{decisionId:guid}"), Authorize(Roles = Editors)]
    public async Task<IActionResult> UpdateDecision(Guid id, Guid decisionId, DecisionInput input, CancellationToken ct) =>
        Result(await meetings.Decision(Access, id, decisionId, input, false, ct));

    private IActionResult Result(MeetingResult result) => result switch
    {
        MeetingResult.Saved => NoContent(),
        MeetingResult.Missing => NotFound(),
        MeetingResult.Conflict => Problem(statusCode: 409, title: "The meeting has changed. Reload its current version."),
        _ => Problem(statusCode: 400, title: "Invalid agenda or participant list.")
    };
}
