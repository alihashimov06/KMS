using System.Security.Claims;
using KMS.Application.Academic;
using KMS.Application.Identity;
using KMS.Infrastructure.Academic;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace KMS.Api.Academic;

[ApiController, Authorize, Route("api/v1")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class TeachingAssignmentsController(SemesterAssignments assignments) : ControllerBase
{
    private const string Editors = AccountAccess.SuperAdmin + ",DepartmentHead,DepartmentSecretary";
    private const string Collection = "semesters/{semesterId:guid}/teaching-assignments";
    private AssignmentAccess Access => new(Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!),
        User.IsInRole(AccountAccess.SuperAdmin), User.IsInRole("DepartmentHead") || User.IsInRole("DepartmentSecretary"));

    [HttpPost("student-groups"), Authorize(Roles = Editors)]
    public async Task<IActionResult> CreateGroup(GroupInput input, CancellationToken ct)
    {
        var id = Guid.NewGuid();
        var result = await assignments.CreateGroup(Access, id, input, ct);
        return result == AssignmentResult.Saved ? CreatedAtAction(nameof(Group), new { id }, new { id }) : Result(result);
    }

    [HttpGet("student-groups")]
    public Task<CalendarPage<GroupInfo>> Groups([FromQuery] Guid? departmentId, [FromQuery] CalendarPaging paging, CancellationToken ct) =>
        assignments.ListGroups(Access, departmentId, paging, ct);

    [HttpGet("student-groups/{id:guid}")]
    public async Task<ActionResult<GroupInfo>> Group(Guid id, CancellationToken ct)
    {
        var result = await assignments.Group(Access, id, ct);
        return result is null ? NotFound() : Ok(result);
    }

    [HttpGet(Collection)]
    public async Task<ActionResult<CalendarPage<AssignmentInfo>>> List(Guid semesterId, [FromQuery] Guid? teacherId,
        [FromQuery] Guid? subjectId, [FromQuery] Guid? groupId, [FromQuery] CalendarPaging paging, CancellationToken ct)
    {
        var page = await assignments.List(Access, semesterId, teacherId, subjectId, groupId, paging, ct);
        return page is null ? NotFound() : Ok(page);
    }

    [HttpGet(Collection + "/{id:guid}")]
    public async Task<ActionResult<AssignmentInfo>> Get(Guid semesterId, Guid id, CancellationToken ct)
    {
        var result = await assignments.Find(Access, semesterId, id, ct);
        return result is null ? NotFound() : Ok(result);
    }

    [HttpPost(Collection), Authorize(Roles = Editors)]
    public async Task<IActionResult> Create(Guid semesterId, AssignmentInput input, CancellationToken ct)
    {
        var id = Guid.NewGuid();
        var result = await assignments.Write(Access, semesterId, id, input, true, ct);
        return result == AssignmentResult.Saved ? CreatedAtAction(nameof(Get), new { semesterId, id }, new { id }) : Result(result);
    }

    [HttpPut(Collection + "/{id:guid}"), Authorize(Roles = Editors)]
    public async Task<IActionResult> Update(Guid semesterId, Guid id, AssignmentInput input, CancellationToken ct) =>
        Result(await assignments.Write(Access, semesterId, id, input, false, ct));

    [HttpDelete(Collection + "/{id:guid}"), Authorize(Roles = Editors)]
    public async Task<IActionResult> Delete(Guid semesterId, Guid id, CancellationToken ct) =>
        Result(await assignments.Write(Access, semesterId, id, null, false, ct));

    private IActionResult Result(AssignmentResult result) => result switch
    {
        AssignmentResult.Saved => NoContent(),
        AssignmentResult.Missing => NotFound(),
        AssignmentResult.ReadOnly => Problem(statusCode: 409, title: "The academic period is read-only."),
        AssignmentResult.Inactive => Problem(statusCode: 409, title: "Select an active subject and teacher."),
        _ => Problem(statusCode: 409, title: "The record conflicts with an existing group or assignment.")
    };
}
