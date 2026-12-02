using KMS.Application.Academic;
using KMS.Application.Documents;
using KMS.Domain.Documents;
using KMS.Infrastructure.Organization;
using KMS.Infrastructure.Notifications;
using KMS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace KMS.Infrastructure.Documents;

public enum VersionResult { Created, Missing, Conflict }
public enum ReviewAction { Submit, Approve, Return, Archive }
public enum ReviewResult { Saved, Missing, Conflict }

public sealed class DocumentRegistry(KmsDbContext db, OrganizationDirectory directory, TimeProvider clock, NotificationInbox inbox)
{
    private IQueryable<Document> Visible(Guid actor)
    {
        var departments = directory.Departments(actor, false).Select(dep => dep.Id);
        return db.Set<Document>().Where(d => departments.Contains(d.DepartmentId));
    }

    public async Task<CalendarPage<DocumentSummary>> List(Guid actor, string? category, CalendarPaging paging, bool archived, CancellationToken ct)
    {
        var docs = archived ? Visible(actor).Where(d => d.Status == "Archived")
            : Visible(actor).Where(d => d.Status != "Archived");
        if (category != null) docs = docs.Where(d => d.Category == category);
        var total = await docs.CountAsync(ct);
        var rows = await docs.OrderByDescending(d => d.CreatedAt).ThenBy(d => d.Id)
            .Skip((paging.Page - 1) * paging.PageSize).Take(paging.PageSize)
            .Select(d => new DocumentSummary(d.Id, d.Title, d.Category, d.Status, d.DepartmentId, d.AuthorId,
                d.CreatedAt, d.CurrentVersion)).ToListAsync(ct);
        return new(rows, paging.Page, paging.PageSize, total);
    }

    public Task<DocumentDetails?> Get(Guid actor, Guid id, CancellationToken ct) =>
        Visible(actor).Where(d => d.Id == id).Select(d => new DocumentDetails(
            new DocumentSummary(d.Id, d.Title, d.Category, d.Status, d.DepartmentId, d.AuthorId, d.CreatedAt, d.CurrentVersion),
            d.Versions.OrderBy(v => v.Number).Select(v => new DocumentVersionInfo(v.Number, v.FileName,
                v.ContentType, v.Content.Length, v.UploadedBy, v.UploadedAt)).ToList(),
            d.Versions.SelectMany(v => v.ReviewEvents).OrderBy(e => e.Id)
                .Select(e => new DocumentReviewInfo(e.Version, e.Status, e.ActorId, e.At, e.Comment)).ToList()))
            .AsSingleQuery().SingleOrDefaultAsync(ct);

    public Task<DocumentFile?> Download(Guid actor, Guid id, int number, CancellationToken ct) =>
        Visible(actor).Where(d => d.Id == id).SelectMany(d => d.Versions).Where(v => v.Number == number)
            .Select(v => new DocumentFile(v.FileName, v.ContentType, v.Content)).SingleOrDefaultAsync(ct);

    public async Task<Guid?> Create(Guid actor, string title, string category, DocumentFile file, CancellationToken ct)
    {
        var department = await directory.Departments(actor, false).Select(d => (Guid?)d.Id).SingleOrDefaultAsync(ct);
        if (department == null) return null;
        var id = Guid.NewGuid();
        var now = clock.GetUtcNow();
        db.Add(new Document { Id = id, DepartmentId = department.Value, AuthorId = actor,
            Title = title.Trim(), Category = category.Trim(), CreatedAt = now });
        AddVersion(actor, id, 1, now, file);
        await db.SaveChangesAsync(ct);
        return id;
    }

    public async Task<VersionResult> Append(Guid actor, Guid id, int expected, DocumentFile file, CancellationToken ct)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        var doc = Visible(actor).Where(d => d.Id == id);
        var changed = await doc.Where(d => d.CurrentVersion == expected &&
                (d.Status == "Draft" || d.Status == "ReturnedForRevision"))
            .ExecuteUpdateAsync(s => s.SetProperty(d => d.CurrentVersion, d => d.CurrentVersion + 1)
                .SetProperty(d => d.Status, "Draft"), ct);
        if (changed == 0)
            return await doc.AnyAsync(ct) ? VersionResult.Conflict : VersionResult.Missing;

        AddVersion(actor, id, expected + 1, clock.GetUtcNow(), file);
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return VersionResult.Created;
    }

    public async Task<ReviewResult> Review(Guid actor, Guid id, int expected, ReviewAction action, string? comment, CancellationToken ct)
    {
        var (from, to) = action switch
        {
            ReviewAction.Submit => ("Draft", "Submitted"),
            ReviewAction.Approve => ("Submitted", "Approved"),
            ReviewAction.Return => ("Submitted", "ReturnedForRevision"),
            ReviewAction.Archive => ("Approved", "Archived"),
            _ => throw new ArgumentOutOfRangeException(nameof(action))
        };
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        var doc = Visible(actor).Where(d => d.Id == id);
        var changed = await doc.Where(d => d.CurrentVersion == expected && d.Status == from)
            .ExecuteUpdateAsync(s => s.SetProperty(d => d.Status, to), ct);
        if (changed == 0)
            return await doc.AnyAsync(ct) ? ReviewResult.Conflict : ReviewResult.Missing;

        db.Add(new DocumentReviewEvent { DocumentId = id, Version = expected, Status = to,
            ActorId = actor, At = clock.GetUtcNow(), Comment = comment?.Trim() });
        var document = await doc.Select(d => new { d.DepartmentId, d.AuthorId, d.Title }).SingleAsync(ct);
        var recipients = db.Users.Where(u => u.IsActive && u.DepartmentId == document.DepartmentId);
        if (action == ReviewAction.Submit)
        {
            var heads = from membership in db.UserRoles
                        join role in db.Roles on membership.RoleId equals role.Id
                        where role.NormalizedName == "DEPARTMENTHEAD"
                        select membership.UserId;
            recipients = recipients.Where(u => heads.Contains(u.Id));
        }
        else
        {
            var submitters = db.Set<DocumentReviewEvent>().Where(e => e.DocumentId == id && e.Version == expected
                && e.Status == "Submitted").Select(e => e.ActorId);
            recipients = recipients.Where(u => u.Id == document.AuthorId || submitters.Contains(u.Id));
        }
        var message = action switch
        {
            ReviewAction.Submit => "Sənəd yoxlamaya təqdim edildi",
            ReviewAction.Approve => "Sənəd təsdiqləndi",
            ReviewAction.Return => "Sənəd düzəlişə qaytarıldı",
            ReviewAction.Archive => "Sənəd arxivləşdirildi",
            _ => throw new ArgumentOutOfRangeException(nameof(action))
        };
        foreach (var recipient in await recipients.Select(u => u.Id).ToListAsync(ct))
            inbox.Add(recipient, document.DepartmentId, $"Document{to}", id, expected, $"{message}: {document.Title}");
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return ReviewResult.Saved;
    }

    private void AddVersion(Guid actor, Guid id, int number, DateTimeOffset now, DocumentFile file)
    {
        db.Add(new DocumentVersion { DocumentId = id, Number = number, UploadedBy = actor, UploadedAt = now,
            FileName = file.FileName, ContentType = file.ContentType, Content = file.Content });
        db.Add(new OrganizationAudit { ActorId = actor, ResourceId = id, ResourceType = "Document",
            Action = $"Version:{number}", At = now });
    }
}
