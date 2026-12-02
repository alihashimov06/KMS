using System.Linq.Expressions;
using KMS.Application.Subjects;
using KMS.Domain.Academic;
using KMS.Infrastructure.Organization;
using KMS.Infrastructure.Persistence;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace KMS.Infrastructure.Subjects;

public enum SubjectResult { Saved, Missing, Conflict }

public sealed class SubjectCatalog(KmsDbContext db, OrganizationDirectory directory)
{
    private static readonly Expression<Func<Subject, SubjectInfo>> Info = s =>
        new SubjectInfo(s.Id, s.DepartmentId, s.Code, s.Name, s.Credits, s.Description, s.IsActive);

    private IQueryable<Subject> Visible(Guid actor, bool admin)
    {
        var departments = directory.Departments(actor, admin).Select(d => d.Id);
        return db.Set<Subject>().Where(s => departments.Contains(s.DepartmentId));
    }

    public Task<SubjectInfo?> FindAsync(Guid actor, bool admin, Guid id, CancellationToken ct) =>
        Visible(actor, admin).Where(s => s.Id == id).Select(Info).SingleOrDefaultAsync(ct);

    public async Task<SubjectPage> ListAsync(Guid actor, bool admin, SubjectQuery query, CancellationToken ct)
    {
        var rows = Visible(actor, admin);
        if (query.DepartmentId.HasValue) rows = rows.Where(s => s.DepartmentId == query.DepartmentId);
        if (query.IsActive.HasValue) rows = rows.Where(s => s.IsActive == query.IsActive);
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim();
            rows = rows.Where(s => s.Code.Contains(term) || s.Name.Contains(term));
        }
        var total = await rows.CountAsync(ct);
        var sorted = query.Sort switch
        {
            "code" => rows.OrderBy(s => s.Code),
            "-code" => rows.OrderByDescending(s => s.Code),
            "-name" => rows.OrderByDescending(s => s.Name),
            _ => rows.OrderBy(s => s.Name)
        };
        var items = await sorted.ThenBy(s => s.Id).Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize).Select(Info).ToListAsync(ct);
        return new(items, total, query.Page, query.PageSize);
    }

    public async Task<SubjectResult> CreateAsync(Guid actor, bool admin, Guid id, CreateSubject input, CancellationToken ct)
    {
        if (!await directory.Departments(actor, admin).AnyAsync(d => d.Id == input.DepartmentId, ct))
            return SubjectResult.Missing;
        var subject = new Subject { Id = id, DepartmentId = input.DepartmentId, Name = input.Name.Trim(), Code = input.Code.Trim() };
        db.Add(subject);
        Apply(subject, input);
        return await SaveAsync(actor, subject, "Create", ct);
    }

    public async Task<SubjectResult> UpdateAsync(Guid actor, bool admin, Guid id, SubjectDetails input, CancellationToken ct)
    {
        var subject = await Visible(actor, admin).AsTracking().SingleOrDefaultAsync(s => s.Id == id, ct);
        if (subject is null) return SubjectResult.Missing;
        Apply(subject, input);
        return await SaveAsync(actor, subject, "Update", ct);
    }

    public async Task<SubjectResult> DeactivateAsync(Guid actor, bool admin, Guid id, CancellationToken ct)
    {
        var subject = await Visible(actor, admin).AsTracking().SingleOrDefaultAsync(s => s.Id == id, ct);
        if (subject is null) return SubjectResult.Missing;
        if (!subject.IsActive) return SubjectResult.Saved;
        subject.IsActive = false;
        return await SaveAsync(actor, subject, "Deactivate", ct);
    }

    private static void Apply(Subject subject, SubjectDetails input)
    {
        subject.Code = input.Code.Trim();
        subject.Name = input.Name.Trim();
        subject.Credits = input.Credits;
        subject.Description = input.Description?.Trim();
        subject.IsActive = input.IsActive;
    }

    private async Task<SubjectResult> SaveAsync(Guid actor, Subject subject, string action, CancellationToken ct)
    {
        db.Add(new OrganizationAudit { ActorId = actor, ResourceId = subject.Id, ResourceType = "Subject", Action = action });
        try
        {
            await db.SaveChangesAsync(ct);
            return SubjectResult.Saved;
        }
        catch (DbUpdateConcurrencyException) { return SubjectResult.Conflict; }
        catch (DbUpdateException e) when (e.InnerException is SqlException { Number: 2601 or 2627 }) { return SubjectResult.Conflict; }
        catch (DbUpdateException e) when (e.InnerException is SqlException { Number: 547 }) { return SubjectResult.Missing; }
    }
}
