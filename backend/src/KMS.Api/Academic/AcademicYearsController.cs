using System.Security.Claims;
using KMS.Application.Academic;
using KMS.Application.Identity;
using KMS.Infrastructure.Academic;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace KMS.Api.Academic;

[ApiController, Authorize, Route("api/v1/academic-years")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class AcademicYearsController(AcademicCalendar calendar) : ControllerBase
{
    private Guid Actor => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
    private bool Admin => User.IsInRole(AccountAccess.SuperAdmin);

    [HttpGet]
    public Task<CalendarPage<AcademicYearInfo>> List([FromQuery] Guid? universityId, [FromQuery] CalendarPaging page, CancellationToken ct) =>
        calendar.ListYears(Actor, Admin, universityId, page, ct);

    [HttpGet("{yearId:guid}")]
    public async Task<ActionResult<AcademicYearInfo>> GetYear(Guid yearId, CancellationToken ct)
    {
        var year = await calendar.GetYear(Actor, Admin, yearId, ct);
        return year is null ? NotFound() : Ok(year);
    }

    [HttpPost, Authorize(Roles = AccountAccess.SuperAdmin)]
    public async Task<IActionResult> CreateYear(CreateAcademicYear input, CancellationToken ct)
    {
        var id = Guid.NewGuid();
        var result = await calendar.CreateYear(Actor, id, input, ct);
        return result == CalendarResult.Saved ? CreatedAtAction(nameof(GetYear), new { yearId = id }, new { id }) : Result(result);
    }

    [HttpPut("{yearId:guid}"), Authorize(Roles = AccountAccess.SuperAdmin)]
    public async Task<IActionResult> UpdateYear(Guid yearId, PeriodInput input, CancellationToken ct) =>
        Result(await calendar.UpdateYear(Actor, yearId, input, ct));

    [HttpPost("{yearId:guid}/close"), Authorize(Roles = AccountAccess.SuperAdmin)]
    public async Task<IActionResult> Close(Guid yearId, CancellationToken ct) =>
        Result(await calendar.UpdateYear(Actor, yearId, null, ct));

    [HttpGet("{yearId:guid}/semesters")]
    public async Task<ActionResult<CalendarPage<SemesterInfo>>> ListSemesters(Guid yearId, [FromQuery] CalendarPaging page, CancellationToken ct)
    {
        var semesters = await calendar.ListSemesters(Actor, Admin, yearId, page, ct);
        return semesters is null ? NotFound() : Ok(semesters);
    }

    [HttpGet("{yearId:guid}/semesters/{id:guid}")]
    public async Task<ActionResult<SemesterInfo>> GetSemester(Guid yearId, Guid id, CancellationToken ct)
    {
        var semester = await calendar.GetSemester(Actor, Admin, yearId, id, ct);
        return semester is null ? NotFound() : Ok(semester);
    }

    [HttpPost("{yearId:guid}/semesters"), Authorize(Roles = AccountAccess.SuperAdmin)]
    public async Task<IActionResult> CreateSemester(Guid yearId, PeriodInput input, CancellationToken ct)
    {
        var id = Guid.NewGuid();
        var result = await calendar.WriteSemester(Actor, yearId, id, input, true, ct);
        return result == CalendarResult.Saved ? CreatedAtAction(nameof(GetSemester), new { yearId, id }, new { id }) : Result(result);
    }

    [HttpPut("{yearId:guid}/semesters/{id:guid}"), Authorize(Roles = AccountAccess.SuperAdmin)]
    public async Task<IActionResult> UpdateSemester(Guid yearId, Guid id, PeriodInput input, CancellationToken ct) =>
        Result(await calendar.WriteSemester(Actor, yearId, id, input, false, ct));

    private IActionResult Result(CalendarResult result) => result switch
    {
        CalendarResult.Saved => NoContent(),
        CalendarResult.Missing => NotFound(),
        CalendarResult.InvalidDates => Problem(statusCode: 400, title: "Semester dates must fit within the academic year."),
        CalendarResult.ReadOnly => Problem(statusCode: 409, title: "The academic period is read-only."),
        _ => Problem(statusCode: 409, title: "This period name already exists within its parent.")
    };
}
