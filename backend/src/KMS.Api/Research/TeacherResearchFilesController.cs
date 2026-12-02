using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using KMS.Application.Research;
using KMS.Infrastructure.Reports;
using KMS.Infrastructure.Research;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace KMS.Api.Research;

[ApiController, Authorize(Roles = "Teacher"), Route("api/v1/scientific-activities")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class TeacherResearchFilesController(ScientificActivities activities) : ControllerBase
{
    private Guid Actor => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    [HttpGet("my-report")]
    public async Task<IActionResult> Report([FromQuery, Required, RegularExpression("^(pdf|xlsx)$")] string format, CancellationToken ct)
    {
        var owner = (await activities.Authors(Actor, ct)).SingleOrDefault(a => a.IsSelf);
        if (owner == null) return NotFound();
        var records = await activities.PersonalCatalog(Actor, ct);
        var report = DepartmentReports.Build(owner.Name, records, includeDescription: true);
        return format == "pdf"
            ? File(ReportExport.Pdf(report), "application/pdf", "elmi-islerim.pdf")
            : File(ReportExport.Excel(report), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "elmi-islerim.xlsx");
    }

    [HttpPost("import/preview"), RequestSizeLimit(6_000_000)]
    public IActionResult Preview(IFormFile file)
    {
        if (file.Length is 0 or > 5_000_000) return BadRequest();
        using var stream = new MemoryStream();
        file.CopyTo(stream);
        stream.Position = 0;
        try { return Ok(ResearchFile.Read(stream, Path.GetExtension(file.FileName).ToLowerInvariant())); }
        catch (Exception e) when (e is not (OutOfMemoryException or OperationCanceledException))
        {
            return UnprocessableEntity();
        }
    }

    [HttpPost("import")]
    public async Task<IActionResult> Import([FromBody, MinLength(1), MaxLength(200)] List<ScientificActivityInput> rows, CancellationToken ct)
    {
        var (result, added) = await activities.Import(Actor, rows, ct);
        if (result == ActivityResult.Missing) return NotFound();
        if (result != ActivityResult.Saved) return BadRequest();
        return Ok(new { added, skipped = rows.Count - added });
    }
}
