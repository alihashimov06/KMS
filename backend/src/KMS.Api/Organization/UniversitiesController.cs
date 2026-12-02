using KMS.Application.Identity;
using KMS.Application.Organization;
using KMS.Domain.Organization;
using KMS.Infrastructure.Organization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace KMS.Api.Organization;

[Route("api/v1/universities")]
public sealed class UniversitiesController(OrganizationDirectory directory, OrganizationChanges changes)
    : OrganizationController<University>(changes)
{
    protected override IQueryable<OrganizationItem> Visible() => directory.Universities(ActorId, IsAdmin);

    [HttpGet]
    public Task<OrganizationPage> List([FromQuery] DirectoryQuery options, CancellationToken ct) =>
        ListAsync(Visible(), options, ct);

    [HttpPost, Authorize(Roles = AccountAccess.SuperAdmin)]
    public async Task<IActionResult> Create(NameRequest request, CancellationToken ct)
    {
        var id = Guid.NewGuid();
        return Result(await Changes.CreateUniversity(ActorId, id, request.Name, ct), id);
    }
}
