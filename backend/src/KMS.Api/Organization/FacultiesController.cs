using KMS.Application.Identity;
using KMS.Application.Organization;
using KMS.Domain.Organization;
using KMS.Infrastructure.Organization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace KMS.Api.Organization;

[Route("api/v1/faculties")]
public sealed class FacultiesController(OrganizationDirectory directory, OrganizationChanges changes)
    : OrganizationController<Faculty>(changes)
{
    protected override IQueryable<OrganizationItem> Visible() => directory.Faculties(ActorId, IsAdmin);

    [HttpGet]
    public Task<OrganizationPage> List([FromQuery] DirectoryQuery options, [FromQuery] Guid? universityId, CancellationToken ct) =>
        ListAsync(directory.Faculties(ActorId, IsAdmin, universityId), options, ct);

    [HttpPost, Authorize(Roles = AccountAccess.SuperAdmin)]
    public async Task<IActionResult> Create(FacultyRequest request, CancellationToken ct)
    {
        var id = Guid.NewGuid();
        return Result(await Changes.CreateFaculty(ActorId, id, request.UniversityId, request.Name, ct), id);
    }
}
