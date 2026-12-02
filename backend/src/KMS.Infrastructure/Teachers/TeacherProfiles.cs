using System.Linq.Expressions;
using KMS.Application.Teachers;
using KMS.Domain.Teachers;
using KMS.Infrastructure.Organization;
using KMS.Infrastructure.Persistence;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace KMS.Infrastructure.Teachers;

public sealed record TeacherAccess(Guid ActorId, bool IsAdmin, bool IsDepartmentStaff);
public enum TeacherResult { Saved, Missing, InvalidAccount, Conflict }

public sealed class TeacherProfiles(KmsDbContext db)
{
    private static readonly Expression<Func<Teacher, TeacherProfile>> Profile = t => new TeacherProfile(
        t.Id, t.DepartmentId, t.FirstName, t.LastName, t.MiddleName, t.Email, t.PhoneNumber, t.AcademicDegree,
        t.AcademicTitle, t.Position, t.EmploymentStatus, t.CreatedAt, t.UpdatedAt);

    internal IQueryable<Teacher> Visible(TeacherAccess access)
    {
        var rows = db.Set<Teacher>().AsQueryable();
        if (access.IsAdmin) return rows;
        rows = rows.Where(t => db.Users.Any(u => u.Id == access.ActorId && u.DepartmentId == t.DepartmentId));
        return access.IsDepartmentStaff ? rows : rows.Where(t => t.ApplicationUserId == access.ActorId);
    }

    public Task<TeacherProfile?> GetAsync(TeacherAccess access, Guid id, CancellationToken ct) =>
        Visible(access).AsNoTracking().Where(t => t.Id == id).Select(Profile).SingleOrDefaultAsync(ct);

    public async Task<TeacherPage> ListAsync(TeacherAccess access, TeacherQuery query, CancellationToken ct)
    {
        var rows = Visible(access).AsNoTracking();
        if (query.DepartmentId.HasValue) rows = rows.Where(t => t.DepartmentId == query.DepartmentId);
        if (query.Position is not null) rows = rows.Where(t => t.Position == query.Position.Trim());
        if (query.EmploymentStatus is not null) rows = rows.Where(t => t.EmploymentStatus == query.EmploymentStatus);
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim();
            rows = rows.Where(t => (t.FirstName + " " + t.LastName).Contains(term) ||
                (t.MiddleName != null && t.MiddleName.Contains(term)) || t.Email.Contains(term));
        }
        var total = await rows.CountAsync(ct);
        var ordered = query.Sort == "-name" ? rows.OrderByDescending(t => t.LastName).ThenByDescending(t => t.FirstName)
            : rows.OrderBy(t => t.LastName).ThenBy(t => t.FirstName);
        var items = await ordered.ThenBy(t => t.Id).Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize).Select(Profile).ToListAsync(ct);
        return new TeacherPage(items, total, query.Page, query.PageSize);
    }

    public async Task<TeacherResult> CreateAsync(TeacherAccess access, Guid id, CreateTeacher input, CancellationToken ct)
    {
        if (!access.IsAdmin && !await db.Users.AnyAsync(u => u.Id == access.ActorId && u.DepartmentId == input.DepartmentId, ct))
            return TeacherResult.Missing;
        var teacher = new Teacher { Id = id, DepartmentId = input.DepartmentId, CreatedAt = DateTimeOffset.UtcNow };
        Apply(teacher, input);
        db.Add(teacher);
        return await SaveAsync(teacher, access.ActorId, "Create", ct);
    }

    public async Task<TeacherResult> UpdateAsync(TeacherAccess access, Guid id, TeacherDetails input, CancellationToken ct)
    {
        var teacher = await Visible(access).SingleOrDefaultAsync(t => t.Id == id, ct);
        if (teacher is null) return TeacherResult.Missing;
        Apply(teacher, input);
        return await SaveAsync(teacher, access.ActorId, "Update", ct);
    }

    public async Task<TeacherResult> LinkAsync(TeacherAccess access, Guid id, Guid? accountId, CancellationToken ct)
    {
        var teacher = await Visible(access).SingleOrDefaultAsync(t => t.Id == id, ct);
        if (teacher is null) return TeacherResult.Missing;
        if (accountId.HasValue && !await db.Users.AnyAsync(u => u.Id == accountId && u.DepartmentId == teacher.DepartmentId, ct))
            return TeacherResult.InvalidAccount;
        teacher.ApplicationUserId = accountId;
        return await SaveAsync(teacher, access.ActorId, "AccountLink", ct);
    }

    public async Task<TeacherResult> SetPhoneAsync(TeacherAccess access, Guid id, string? phone, CancellationToken ct)
    {
        var teacher = await Visible(access).SingleOrDefaultAsync(t => t.Id == id && t.ApplicationUserId == access.ActorId, ct);
        if (teacher is null) return TeacherResult.Missing;
        teacher.PhoneNumber = phone?.Trim();
        return await SaveAsync(teacher, access.ActorId, "Contact", ct);
    }

    private static void Apply(Teacher t, TeacherDetails input)
    {
        t.FirstName = input.FirstName.Trim();
        t.LastName = input.LastName.Trim();
        t.MiddleName = input.MiddleName?.Trim();
        t.Email = input.Email.Trim();
        t.PhoneNumber = input.PhoneNumber?.Trim();
        t.AcademicDegree = input.AcademicDegree?.Trim();
        t.AcademicTitle = input.AcademicTitle?.Trim();
        t.Position = input.Position.Trim();
        t.EmploymentStatus = input.EmploymentStatus;
    }

    private async Task<TeacherResult> SaveAsync(Teacher teacher, Guid actorId, string action, CancellationToken ct)
    {
        teacher.UpdatedAt = DateTimeOffset.UtcNow;
        db.Add(new OrganizationAudit { ActorId = actorId, ResourceId = teacher.Id, ResourceType = "Teacher", Action = action });
        try
        {
            await db.SaveChangesAsync(ct);
            return TeacherResult.Saved;
        }
        catch (DbUpdateConcurrencyException) { return TeacherResult.Conflict; }
        catch (DbUpdateException e) when (e.InnerException is SqlException { Number: 2601 or 2627 }) { return TeacherResult.Conflict; }
        catch (DbUpdateException e) when (e.InnerException is SqlException { Number: 547 }) { return TeacherResult.Missing; }
    }
}
