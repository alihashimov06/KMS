using System.Security.Claims;
using KMS.Application.Dashboard;
using KMS.Infrastructure.Dashboard;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace KMS.Api.Dashboard;

[ApiController, Route("api/v1/departments/{departmentId:guid}/dashboard"), Authorize(Roles = "DepartmentHead")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class DashboardController(DepartmentDashboard dashboard) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<DashboardStatistics>> Get(Guid departmentId, CancellationToken ct)
    {
        var actor = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var result = await dashboard.Read(actor, departmentId, ct);
        return result == null ? NotFound() : Ok(result);
    }
}
