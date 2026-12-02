using KMS.Application.Academic;
using KMS.Domain.Academic;
using KMS.Domain.Organization;
using KMS.Domain.Teachers;
using KMS.Infrastructure.Organization;
using KMS.Infrastructure.Persistence;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace KMS.Infrastructure.Academic;

public sealed record AssignmentAccess(Guid Actor, bool Admin, bool Staff);
public enum AssignmentResult { Saved, Missing, ReadOnly, Inactive, Conflict }

public sealed class SemesterAssignments(KmsDbContext db, OrganizationDirectory directory, AcademicCalendar calendar)
{
    private IQueryable<Guid> Departments(AssignmentAccess access) =>
        directory.Departments(access.Actor, access.Admin).Select(d => d.Id);

    private IQueryable<StudentGroup> Groups(AssignmentAccess access)
    {
        var departments = Departments(access);
        return db.Set<StudentGroup>().Where(g => departments.Contains(g.DepartmentId));
    }

    public async Task<CalendarPage<GroupInfo>> ListGroups(AssignmentAccess access, Guid? departmentId, CalendarPaging page, CancellationToken ct)
    {
        var rows = Groups(access);
        if (departmentId.HasValue) rows = rows.Where(g => g.DepartmentId == departmentId);
        var total = await rows.CountAsync(ct);
        var items = await rows.OrderBy(g => g.Code).ThenBy(g => g.Id).Skip((page.Page - 1) * page.PageSize)
            .Take(page.PageSize).Select(g => new GroupInfo(g.Id, g.DepartmentId, g.Code)).ToListAsync(ct);
        return new(items, page.Page, page.PageSize, total);
    }

    public Task<GroupInfo?> Group(AssignmentAccess access, Guid id, CancellationToken ct) =>
        Groups(access).Where(g => g.Id == id).Select(g => new GroupInfo(g.Id, g.DepartmentId, g.Code)).SingleOrDefaultAsync(ct);

    public async Task<AssignmentResult> CreateGroup(AssignmentAccess access, Guid id, GroupInput input, CancellationToken ct)
    {
        if (!await Departments(access).AnyAsync(d => d == input.DepartmentId, ct)) return AssignmentResult.Missing;
        db.Add(new StudentGroup { Id = id, Code = input.Code.Trim(), DepartmentId = input.DepartmentId });
        return await Save(access.Actor, id, "StudentGroup", "Create", ct);
    }

    private IQueryable<TeachingAssignment> Visible(AssignmentAccess access, Guid semesterId)
    {
        var departments = Departments(access);
        var teachers = db.Set<Teacher>().Where(t => departments.Contains(t.DepartmentId));
        if (!access.Staff && !access.Admin) teachers = teachers.Where(t => t.ApplicationUserId == access.Actor);
        var ids = teachers.Select(t => t.Id);
        return db.Set<TeachingAssignment>().Where(a => a.SemesterId == semesterId && ids.Contains(a.TeacherId));
    }

    private IQueryable<Semester> VisibleSemester(AssignmentAccess access, Guid id)
    {
        var universities = directory.Universities(access.Actor, access.Admin).Select(u => u.Id);
        return from s in db.Set<Semester>()
               join y in db.Set<AcademicYear>() on s.AcademicYearId equals y.Id
               where s.Id == id && universities.Contains(y.UniversityId)
               select s;
    }

    private static IQueryable<AssignmentInfo> Project(IQueryable<TeachingAssignment> rows) =>
        rows.Select(a => new AssignmentInfo(a.Id, a.SemesterId, a.SubjectId, a.TeacherId, a.GroupId));

    public Task<AssignmentInfo?> Find(AssignmentAccess access, Guid semesterId, Guid id, CancellationToken ct) =>
        Project(Visible(access, semesterId).Where(a => a.Id == id)).SingleOrDefaultAsync(ct);

    public async Task<CalendarPage<AssignmentInfo>?> List(AssignmentAccess access, Guid semesterId, Guid? teacherId,
        Guid? subjectId, Guid? groupId, CalendarPaging page, CancellationToken ct)
    {
        if (!await VisibleSemester(access, semesterId).AnyAsync(ct)) return null;
        var rows = Visible(access, semesterId);
        if (teacherId.HasValue) rows = rows.Where(a => a.TeacherId == teacherId);
        if (subjectId.HasValue) rows = rows.Where(a => a.SubjectId == subjectId);
        if (groupId.HasValue) rows = rows.Where(a => a.GroupId == groupId);
        var total = await rows.CountAsync(ct);
        var items = await Project(rows.OrderBy(a => a.Id).Skip((page.Page - 1) * page.PageSize).Take(page.PageSize)).ToListAsync(ct);
        return new(items, page.Page, page.PageSize, total);
    }

    public async Task<AssignmentResult> Write(AssignmentAccess access, Guid semesterId, Guid id, AssignmentInput? input,
        bool create, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var yearId = await VisibleSemester(access, semesterId).Select(s => (Guid?)s.AcademicYearId).SingleOrDefaultAsync(ct);
        if (yearId is null) return AssignmentResult.Missing;
        var year = await calendar.LockYear(yearId.Value, ct);
        if (year is null) return AssignmentResult.Missing;
        var semester = await db.Set<Semester>().SingleAsync(s => s.Id == semesterId, ct);
        var assignment = create ? new TeachingAssignment { Id = id, SemesterId = semesterId }
            : await Visible(access, semesterId).AsTracking().SingleOrDefaultAsync(a => a.Id == id, ct);
        if (assignment is null) return AssignmentResult.Missing;
        if (year.IsReadOnly(calendar.Today) || semester.EndsOn < calendar.Today) return AssignmentResult.ReadOnly;
        if (input is null) db.Remove(assignment);
        else
        {
            var departments = Departments(access);
            var resources = await (from subject in db.Set<Subject>()
                                   join teacher in db.Set<Teacher>() on subject.DepartmentId equals teacher.DepartmentId
                                   join groupRow in db.Set<StudentGroup>() on subject.DepartmentId equals groupRow.DepartmentId
                                   join department in db.Set<Department>() on subject.DepartmentId equals department.Id
                                   join faculty in db.Set<Faculty>() on department.FacultyId equals faculty.Id
                                   where subject.Id == input.SubjectId && teacher.Id == input.TeacherId && groupRow.Id == input.GroupId
                                       && departments.Contains(department.Id) && faculty.UniversityId == year.UniversityId
                                   select new { subject.IsActive, teacher.EmploymentStatus }).SingleOrDefaultAsync(ct);
            if (resources is null) return AssignmentResult.Missing;
            if (!resources.IsActive || resources.EmploymentStatus != "Active") return AssignmentResult.Inactive;
            assignment.SubjectId = input.SubjectId;
            assignment.TeacherId = input.TeacherId;
            assignment.GroupId = input.GroupId;
            if (create) db.Add(assignment);
        }
        var action = create ? "Create" : input is null ? "Delete" : "Update";
        var result = await Save(access.Actor, id, "TeachingAssignment", action, ct);
        if (result == AssignmentResult.Saved) await tx.CommitAsync(ct);
        return result;
    }

    private async Task<AssignmentResult> Save(Guid actor, Guid id, string type, string action, CancellationToken ct)
    {
        db.Add(new OrganizationAudit { ActorId = actor, ResourceId = id, ResourceType = type, Action = action });
        try
        {
            await db.SaveChangesAsync(ct);
            return AssignmentResult.Saved;
        }
        catch (DbUpdateConcurrencyException) { return AssignmentResult.Conflict; }
        catch (DbUpdateException e) when (e.InnerException is SqlException { Number: 2601 or 2627 }) { return AssignmentResult.Conflict; }
        catch (DbUpdateException e) when (e.InnerException is SqlException { Number: 547 }) { return AssignmentResult.Missing; }
    }
}
