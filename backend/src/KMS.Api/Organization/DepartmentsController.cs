using KMS.Application.Identity;
using KMS.Application.Organization;
using KMS.Domain.Organization;
using KMS.Infrastructure.Organization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace KMS.Api.Organization;

[Route("api/v1/departments")]
public sealed class DepartmentsController(OrganizationDirectory directory, OrganizationChanges changes)
    : OrganizationController<Department>(changes)
{
    protected override IQueryable<OrganizationItem> Visible() => directory.Departments(ActorId, IsAdmin);

    [HttpGet]
    public Task<OrganizationPage> List([FromQuery] DirectoryQuery options, [FromQuery] Guid? facultyId, CancellationToken ct) =>
        ListAsync(directory.Departments(ActorId, IsAdmin, facultyId), options, ct);

    [HttpPost, Authorize(Roles = AccountAccess.SuperAdmin)]
    public async Task<IActionResult> Create(DepartmentRequest request, CancellationToken ct)
    {
        var id = Guid.NewGuid();
        return Result(await Changes.CreateDepartment(ActorId, id, request.FacultyId, request.Name, ct), id);
    }
}
