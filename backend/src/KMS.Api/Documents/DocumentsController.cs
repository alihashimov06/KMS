using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using KMS.Application.Academic;
using KMS.Application.Documents;
using KMS.Infrastructure.Documents;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace KMS.Api.Documents;

public sealed class RegisterDocumentForm
{
    [Required, MaxLength(200)] public required string Title { get; init; }
    [Required, MaxLength(80)] public required string Category { get; init; }
    [Required] public required IFormFile File { get; init; }
}

public sealed class AppendVersionForm
{
    [Range(1, int.MaxValue - 1)] public int ExpectedVersion { get; init; }
    [Required] public required IFormFile File { get; init; }
}

[ApiController, Route("api/v1/documents"), Authorize(Roles = "DepartmentHead,DepartmentSecretary")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
[RequestSizeLimit(17 * 1024 * 1024)]
public sealed class DocumentsController(DocumentRegistry documents, IConfiguration config) : ControllerBase
{
    private Guid Actor => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    [HttpGet]
    public Task<CalendarPage<DocumentSummary>> List([FromQuery] string? category, [FromQuery] CalendarPaging paging,
        CancellationToken ct) => documents.List(Actor, category, paging, archived: false, ct);

    [HttpGet("archive")]
    public Task<CalendarPage<DocumentSummary>> ArchiveList([FromQuery] string? category, [FromQuery] CalendarPaging paging,
        CancellationToken ct) => documents.List(Actor, category, paging, archived: true, ct);

    [HttpPost("{id:guid}/archive"), Authorize(Roles = "DepartmentHead")]
    public Task<IActionResult> Archive(Guid id, DocumentReviewInput input, CancellationToken ct) =>
        Review(id, input.ExpectedVersion, ReviewAction.Archive, null, ct);

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<DocumentDetails>> Get(Guid id, CancellationToken ct)
    {
        var details = await documents.Get(Actor, id, ct);
        return details is null ? NotFound() : Ok(details);
    }

    [HttpGet("{id:guid}/versions/{number:int:min(1)}/file")]
    public async Task<IActionResult> Download(Guid id, int number, CancellationToken ct)
    {
        var file = await documents.Download(Actor, id, number, ct);
        if (file is null) return NotFound();
        Response.Headers.XContentTypeOptions = "nosniff";
        return File(file.Content, file.ContentType, file.FileName);
    }

    [HttpPost, Consumes("multipart/form-data")]
    public async Task<IActionResult> Register([FromForm] RegisterDocumentForm form, CancellationToken ct)
    {
        var (file, error) = await ReadPdf(form.File, ct);
        if (error != null) return error;
        var id = await documents.Create(Actor, form.Title, form.Category, file!, ct);
        return id == null ? NotFound() : CreatedAtAction(nameof(Get), new { id }, new { id, version = 1 });
    }

    [HttpPost("{id:guid}/versions"), Consumes("multipart/form-data")]
    public async Task<IActionResult> Append(Guid id, [FromForm] AppendVersionForm form, CancellationToken ct)
    {
        var (file, error) = await ReadPdf(form.File, ct);
        if (error != null) return error;
        var result = await documents.Append(Actor, id, form.ExpectedVersion, file!, ct);
        var number = form.ExpectedVersion + 1;
        return result switch {
            VersionResult.Created => CreatedAtAction(nameof(Download), new { id, number }, new { id, version = number }),
            VersionResult.Conflict => Conflict(),
            _ => NotFound()
        };
    }

    [HttpPost("{id:guid}/submit"), Authorize(Roles = "DepartmentSecretary")]
    public Task<IActionResult> Submit(Guid id, DocumentReviewInput input, CancellationToken ct) =>
        Review(id, input.ExpectedVersion, ReviewAction.Submit, null, ct);

    [HttpPost("{id:guid}/approve"), Authorize(Roles = "DepartmentHead")]
    public Task<IActionResult> Approve(Guid id, DocumentReviewInput input, CancellationToken ct) =>
        Review(id, input.ExpectedVersion, ReviewAction.Approve, null, ct);

    [HttpPost("{id:guid}/return"), Authorize(Roles = "DepartmentHead")]
    public Task<IActionResult> Return(Guid id, DocumentReturnInput input, CancellationToken ct) =>
        Review(id, input.ExpectedVersion, ReviewAction.Return, input.Comment, ct);

    private async Task<IActionResult> Review(Guid id, int version, ReviewAction action, string? comment, CancellationToken ct)
    {
        var result = await documents.Review(Actor, id, version, action, comment, ct);
        return result switch
        {
            ReviewResult.Saved => NoContent(),
            ReviewResult.Missing => NotFound(),
            _ => Conflict()
        };
    }

    private async Task<(DocumentFile? File, IActionResult? Error)> ReadPdf(IFormFile upload, CancellationToken ct)
    {
        var limit = config.GetValue("Documents:MaxFileBytes", 5 * 1024 * 1024);
        if (limit is < 1 or > 16 * 1024 * 1024)
            throw new InvalidOperationException("Documents:MaxFileBytes must be between 1 and 16777216.");
        if (upload.Length > limit) return (null, StatusCode(StatusCodes.Status413PayloadTooLarge));
        var name = Path.GetFileName(upload.FileName.Replace('\\', '/'));
        if (name.Length > 255 || name.Any(char.IsControl) ||
            !name.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase) ||
            !string.Equals(upload.ContentType, "application/pdf", StringComparison.OrdinalIgnoreCase))
            return (null, BadRequest("PDF faylı tələb olunur."));
        if (upload.Length < 5) return (null, BadRequest("PDF imzası tapılmadı."));
        var bytes = new byte[(int)upload.Length];
        using var stream = upload.OpenReadStream();
        await stream.ReadExactlyAsync(bytes, ct);
        if (!bytes.AsSpan().StartsWith("%PDF-"u8)) return (null, BadRequest("PDF imzası tapılmadı."));
        return (new DocumentFile(name, "application/pdf", bytes), null);
    }
}
