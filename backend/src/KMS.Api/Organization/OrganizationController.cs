using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using System.Text.Json.Serialization;
using KMS.Application.Identity;
using KMS.Application.Organization;
using KMS.Infrastructure.Organization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace KMS.Api.Organization;

public sealed class DirectoryQuery
{
    [Range(1, 1000000)] public int Page { get; init; } = 1;
    [Range(1, 100)] public int PageSize { get; init; } = 25;
    [MaxLength(200)] public string? Search { get; init; }
    [RegularExpression("^(name|-name)$")] public string Sort { get; init; } = "name";
}

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record NameRequest([Required, MaxLength(200)] string Name);
public sealed record FacultyRequest([Required, MaxLength(200)] string Name, Guid UniversityId);
public sealed record DepartmentRequest([Required, MaxLength(200)] string Name, Guid FacultyId);

[ApiController, Authorize]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public abstract class OrganizationController<T>(OrganizationChanges changes) : ControllerBase where T : class
{
    protected OrganizationChanges Changes { get; } = changes;
    protected Guid ActorId => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
    protected bool IsAdmin => User.IsInRole(AccountAccess.SuperAdmin);
    protected abstract IQueryable<OrganizationItem> Visible();

    protected Task<OrganizationPage> ListAsync(IQueryable<OrganizationItem> rows, DirectoryQuery options, CancellationToken ct) =>
        OrganizationDirectory.PageAsync(rows, options.Search, options.Sort == "-name", options.Page, options.PageSize, ct);

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<OrganizationItem>> Get(Guid id, CancellationToken ct)
    {
        var item = await OrganizationDirectory.FindAsync(Visible(), id, ct);
        return item is null ? NotFound() : Ok(item);
    }

    [HttpPut("{id:guid}"), Authorize(Roles = AccountAccess.SuperAdmin)]
    public async Task<IActionResult> Rename(Guid id, NameRequest request, CancellationToken ct) =>
        Result(await Changes.EditAsync<T>(ActorId, id, request.Name, ct));

    [HttpDelete("{id:guid}"), Authorize(Roles = AccountAccess.SuperAdmin)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct) =>
        Result(await Changes.EditAsync<T>(ActorId, id, null, ct));

    protected IActionResult Result(ChangeResult result, Guid? created = null) => result switch
    {
        ChangeResult.Missing => NotFound(),
        ChangeResult.Conflict => Problem(statusCode: 409, title: "The change conflicts with existing records."),
        ChangeResult.InvalidParent => Problem(statusCode: 400, title: "The specified parent does not exist."),
        _ when created.HasValue => CreatedAtAction(nameof(Get), new { id = created.Value }, new { id = created.Value }),
        _ => NoContent()
    };
}
