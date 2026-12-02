using System.Security.Claims;
using KMS.Application.Identity;
using KMS.Application.Subjects;
using KMS.Infrastructure.Subjects;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace KMS.Api.Subjects;

[ApiController, Authorize, Route("api/v1/subjects")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class SubjectsController(SubjectCatalog catalog) : ControllerBase
{
    private const string Editors = AccountAccess.SuperAdmin + ",DepartmentHead,DepartmentSecretary";
    private Guid Actor => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
    private bool Admin => User.IsInRole(AccountAccess.SuperAdmin);

    [HttpGet]
    public Task<SubjectPage> List([FromQuery] SubjectQuery query, CancellationToken ct) =>
        catalog.ListAsync(Actor, Admin, query, ct);

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<SubjectInfo>> Get(Guid id, CancellationToken ct)
    {
        var subject = await catalog.FindAsync(Actor, Admin, id, ct);
        return subject is null ? NotFound() : Ok(subject);
    }

    [HttpPost, Authorize(Roles = Editors)]
    public async Task<IActionResult> Create(CreateSubject request, CancellationToken ct)
    {
        var id = Guid.NewGuid();
        var result = await catalog.CreateAsync(Actor, Admin, id, request, ct);
        return result == SubjectResult.Saved ? CreatedAtAction(nameof(Get), new { id }, new { id }) : Result(result);
    }

    [HttpPut("{id:guid}"), Authorize(Roles = Editors)]
    public async Task<IActionResult> Update(Guid id, SubjectDetails request, CancellationToken ct) =>
        Result(await catalog.UpdateAsync(Actor, Admin, id, request, ct));

    [HttpDelete("{id:guid}"), Authorize(Roles = Editors)]
    public async Task<IActionResult> Deactivate(Guid id, CancellationToken ct) =>
        Result(await catalog.DeactivateAsync(Actor, Admin, id, ct));

    private IActionResult Result(SubjectResult result) => result switch
    {
        SubjectResult.Saved => NoContent(),
        SubjectResult.Conflict => Problem(statusCode: 409, title: "Duplicate subject code or concurrent change."),
        _ => NotFound()
    };
}
