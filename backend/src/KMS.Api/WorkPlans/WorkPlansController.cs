using System.Security.Claims;
using KMS.Application.Academic;
using KMS.Application.WorkPlans;
using KMS.Domain.WorkPlans;
using KMS.Infrastructure.WorkPlans;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace KMS.Api.WorkPlans;

[ApiController, Route("api/v1/work-plans"), Authorize(Roles = "Teacher,DepartmentHead")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class WorkPlansController(WorkPlanService plans) : ControllerBase
{
    private Guid Actor => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
    private bool Head => User.IsInRole("DepartmentHead");

    [HttpGet]
    public Task<CalendarPage<PlanSummary>> List([FromQuery] Guid? academicYearId, [FromQuery] CalendarPaging paging, CancellationToken ct) =>
        plans.List(Actor, Head, academicYearId, paging, ct);

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<PlanDetails>> Get(Guid id, CancellationToken ct)
    {
        var plan = await plans.Get(Actor, Head, id, ct);
        return plan is null ? NotFound() : Ok(plan);
    }

    [HttpPost]
    public async Task<IActionResult> Create(CreatePlan request, CancellationToken ct)
    {
        var id = Guid.NewGuid();
        if (Head && request.TeacherId is null) return BadRequest();
        if (!Head && request.TeacherId.HasValue) return Forbid();
        var result = await plans.Create(Actor, request.AcademicYearId, id, request.TeacherId, ct);
        return result == PlanResult.Saved ? CreatedAtAction(nameof(Get), new { id }, new { id }) : Result(result);
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Edit(Guid id, EditPlan request, CancellationToken ct)
    {
        if (request.Activities.Any(a => a is null)) return Problem(statusCode: 400, title: "An activity cannot be null.");
        return Result(await plans.Modify(Actor, Head, id, request.Version, null, request.Activities, null, ct));
    }

    [HttpPost("{id:guid}/submit"), Authorize(Roles = "Teacher")]
    public async Task<IActionResult> Submit(Guid id, PlanDecision request, CancellationToken ct) =>
        Result(await plans.Modify(Actor, false, id, request.Version, PlanStatus.Submitted, null, null, ct));

    [HttpPost("{id:guid}/approve"), Authorize(Roles = "DepartmentHead")]
    public async Task<IActionResult> Approve(Guid id, PlanDecision request, CancellationToken ct) =>
        Result(await plans.Modify(Actor, true, id, request.Version, PlanStatus.Approved, null, null, ct));

    [HttpPost("{id:guid}/return"), Authorize(Roles = "DepartmentHead")]
    public async Task<IActionResult> Return(Guid id, ReturnPlan request, CancellationToken ct) =>
        Result(await plans.Modify(Actor, true, id, request.Version, PlanStatus.ReturnedForRevision, null, request.Comment, ct));

    [HttpPost("{id:guid}/reopen")]
    public async Task<IActionResult> Reopen(Guid id, PlanDecision request, CancellationToken ct) =>
        Result(await plans.Modify(Actor, Head, id, request.Version, PlanStatus.Draft, null, null, ct));

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, [FromQuery] PlanDecision request, CancellationToken ct) =>
        Result(await plans.Modify(Actor, Head, id, request.Version, null, null, null, ct, delete: true));

    private IActionResult Result(PlanResult result) => result switch
    {
        PlanResult.Saved => NoContent(),
        PlanResult.Missing => NotFound(),
        PlanResult.Forbidden => Forbid(),
        PlanResult.ReadOnly => Problem(statusCode: 409, title: "The academic year is read-only."),
        _ => Problem(statusCode: 409, title: "The plan already exists, has changed, or does not allow this operation.")
    };
}
