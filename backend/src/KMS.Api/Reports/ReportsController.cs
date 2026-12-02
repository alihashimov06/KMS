using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using KMS.Infrastructure.Reports;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace KMS.Api.Reports;

[ApiController, Route("api/v1/departments/{departmentId:guid}/reports"), Authorize(Roles = "DepartmentHead")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class ReportsController(DepartmentReports reports) : ControllerBase
{
    [HttpGet("scientific-activities")]
    public Task<IActionResult> Research(Guid departmentId, [FromQuery, Required, RegularExpression("^(pdf|xlsx)$")] string format,
        CancellationToken ct) => Export(departmentId, format, ct);

    private async Task<IActionResult> Export(Guid departmentId, string format, CancellationToken ct)
    {
        var actor = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var report = await reports.Read(actor, departmentId, ct);
        if (report == null) return NotFound();
        var file = $"scientific-activities-{departmentId}.{format}";
        return format == "pdf" ? File(ReportExport.Pdf(report), "application/pdf", file)
            : File(ReportExport.Excel(report), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", file);
    }
}
