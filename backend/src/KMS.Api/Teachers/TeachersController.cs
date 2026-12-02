using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using System.Text.Json.Serialization;
using KMS.Application.Identity;
using KMS.Application.Teachers;
using KMS.Infrastructure.Teachers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace KMS.Api.Teachers;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record TeacherAccountRequest([property: JsonRequired] Guid? ApplicationUserId);

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record TeacherContactRequest([property: JsonRequired][Phone, MaxLength(32)] string? PhoneNumber);

[ApiController, Authorize, Route("api/v1/teachers")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class TeachersController(TeacherProfiles profiles) : ControllerBase
{
    private const string Editors = AccountAccess.SuperAdmin + ",DepartmentSecretary";
    private TeacherAccess Access => new(Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!),
        User.IsInRole(AccountAccess.SuperAdmin), User.IsInRole("DepartmentHead") || User.IsInRole("DepartmentSecretary"));

    [HttpGet]
    public Task<TeacherPage> List([FromQuery] TeacherQuery query, CancellationToken ct) =>
        profiles.ListAsync(Access, query, ct);

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<TeacherProfile>> Get(Guid id, CancellationToken ct)
    {
        var profile = await profiles.GetAsync(Access, id, ct);
        return profile is null ? NotFound() : Ok(profile);
    }

    [HttpPost, Authorize(Roles = Editors)]
    public async Task<IActionResult> Create(CreateTeacher request, CancellationToken ct)
    {
        var id = Guid.NewGuid();
        var result = await profiles.CreateAsync(Access, id, request, ct);
        return result == TeacherResult.Saved ? CreatedAtAction(nameof(Get), new { id }, new { id }) : Result(result);
    }

    [HttpPut("{id:guid}"), Authorize(Roles = Editors)]
    public async Task<IActionResult> Update(Guid id, TeacherDetails request, CancellationToken ct) =>
        Result(await profiles.UpdateAsync(Access, id, request, ct));

    [HttpPut("{id:guid}/account"), Authorize(Roles = AccountAccess.SuperAdmin)]
    public async Task<IActionResult> Link(Guid id, TeacherAccountRequest request, CancellationToken ct) =>
        Result(await profiles.LinkAsync(Access, id, request.ApplicationUserId, ct));

    [HttpPut("{id:guid}/contact")]
    public async Task<IActionResult> UpdateOwnPhone(Guid id, TeacherContactRequest request, CancellationToken ct) =>
        Result(await profiles.SetPhoneAsync(Access, id, request.PhoneNumber, ct));

    private IActionResult Result(TeacherResult result) => result switch
    {
        TeacherResult.Saved => NoContent(),
        TeacherResult.Conflict => Problem(statusCode: 409, title: "The profile conflicts with an existing record or concurrent change."),
        TeacherResult.InvalidAccount => Problem(statusCode: 400, title: "Select an account from the same department."),
        _ => NotFound()
    };
}
