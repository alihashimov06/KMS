using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using KMS.Application.Academic;
using KMS.Application.Research;
using KMS.Infrastructure.Research;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace KMS.Api.Research;

[ApiController, Authorize(Roles = "Teacher,DepartmentHead"), Route("api/v1/scientific-activities")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class ScientificActivitiesController(ScientificActivities activities) : ControllerBase
{
    private Guid Actor => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
    private bool Head => User.IsInRole("DepartmentHead");

    [HttpGet]
    public async Task<ActionResult<CalendarPage<ActivityInfo>>> List([FromQuery] Guid? teacherId,
        [FromQuery, RegularExpression(ScientificActivityInput.Categories)] string? category,
        [FromQuery] CalendarPaging paging, CancellationToken ct, [FromQuery] Guid? coauthorId,
        [FromQuery] DateOnly? publishedOn, [FromQuery] DateOnly? from, [FromQuery] DateOnly? to, [FromQuery, MaxLength(200)] string? coauthorName)
    {
        if (from > to) return BadRequest();
        return await activities.List(Actor, Head, teacherId, category, paging, ct, coauthorId, publishedOn, from, to, coauthorName);
    }

    [HttpGet("coauthor-names")]
    public Task<List<string>> Names(CancellationToken ct) => activities.SuggestedNames(Actor, Head, ct);

    [HttpGet("authors")]
    public Task<List<AuthorName>> Authors(CancellationToken ct) => activities.Authors(Actor, ct);

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<ActivityInfo>> Get(Guid id, CancellationToken ct)
    {
        var activity = await activities.Get(Actor, Head, id, ct);
        return activity is null ? NotFound() : Ok(activity);
    }

    [HttpPost, Authorize(Roles = "Teacher")]
    public async Task<IActionResult> Create(ScientificActivityInput input, CancellationToken ct)
    {
        var id = Guid.NewGuid();
        var result = await activities.Create(Actor, id, input, ct);
        return result == ActivityResult.Saved ? CreatedAtAction(nameof(Get), new { id }, new { id }) : result == ActivityResult.Invalid ? BadRequest() : NotFound();
    }

    [HttpPut("{id:guid}"), Authorize(Roles = "Teacher")]
    public async Task<IActionResult> Update(Guid id, UpdateActivity input, CancellationToken ct) =>
        (await activities.Update(Actor, id, input, ct)) switch
        {
            ActivityResult.Saved => NoContent(),
            ActivityResult.Invalid => BadRequest(),
            ActivityResult.Conflict => Problem(statusCode: 409, title: "The record has changed. Reload the current version."),
            _ => NotFound()
        };
}
