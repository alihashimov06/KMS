using KMS.Application.Academic;
using KMS.Domain.Academic;
using KMS.Infrastructure.Organization;
using KMS.Infrastructure.Persistence;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace KMS.Infrastructure.Academic;

public enum CalendarResult { Saved, Missing, InvalidDates, Conflict, ReadOnly }

public sealed class AcademicCalendar(KmsDbContext db, OrganizationDirectory directory, TimeProvider clock)
{
    private static readonly TimeZoneInfo Zone = TimeZoneInfo.FindSystemTimeZoneById("Asia/Baku");
    internal DateOnly Today => DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(clock.GetUtcNow(), Zone).DateTime);

    private IQueryable<AcademicYear> VisibleYears(Guid actor, bool admin)
    {
        var universities = directory.Universities(actor, admin).Select(u => u.Id);
        return db.Set<AcademicYear>().Where(y => universities.Contains(y.UniversityId));
    }

    public async Task<CalendarPage<AcademicYearInfo>> ListYears(Guid actor, bool admin, Guid? universityId, CalendarPaging page, CancellationToken ct)
    {
        var rows = VisibleYears(actor, admin);
        if (universityId.HasValue) rows = rows.Where(y => y.UniversityId == universityId);
        var total = await rows.CountAsync(ct);
        var today = Today;
        var items = await rows.OrderByDescending(y => y.StartsOn).ThenBy(y => y.Id)
            .Skip((page.Page - 1) * page.PageSize).Take(page.PageSize)
            .Select(y => new AcademicYearInfo(y.Id, y.UniversityId, y.Name, y.StartsOn, y.EndsOn,
                y.ClosedAt, y.ClosedAt != null || y.EndsOn < today)).ToListAsync(ct);
        return new(items, page.Page, page.PageSize, total);
    }

    public async Task<AcademicYearInfo?> GetYear(Guid actor, bool admin, Guid id, CancellationToken ct)
    {
        var year = await VisibleYears(actor, admin).AsNoTracking().SingleOrDefaultAsync(y => y.Id == id, ct);
        return year is null ? null : new(year.Id, year.UniversityId, year.Name, year.StartsOn, year.EndsOn, year.ClosedAt, year.IsReadOnly(Today));
    }

    public async Task<CalendarPage<SemesterInfo>?> ListSemesters(Guid actor, bool admin, Guid yearId, CalendarPaging page, CancellationToken ct)
    {
        var years = VisibleYears(actor, admin).Where(y => y.Id == yearId);
        if (!await years.AnyAsync(ct)) return null;
        var rows = db.Set<Semester>().Where(s => years.Any(y => y.Id == s.AcademicYearId));
        var total = await rows.CountAsync(ct);
        var items = await rows.OrderBy(s => s.StartsOn).ThenBy(s => s.Id).Skip((page.Page - 1) * page.PageSize)
            .Take(page.PageSize).Select(s => new SemesterInfo(s.Id, s.AcademicYearId, s.Name, s.StartsOn, s.EndsOn)).ToListAsync(ct);
        return new(items, page.Page, page.PageSize, total);
    }

    public Task<SemesterInfo?> GetSemester(Guid actor, bool admin, Guid yearId, Guid id, CancellationToken ct)
    {
        var years = VisibleYears(actor, admin).Where(y => y.Id == yearId);
        return db.Set<Semester>().Where(s => s.Id == id && years.Any(y => y.Id == s.AcademicYearId))
            .Select(s => new SemesterInfo(s.Id, s.AcademicYearId, s.Name, s.StartsOn, s.EndsOn)).SingleOrDefaultAsync(ct);
    }

    public async Task<CalendarResult> CreateYear(Guid actor, Guid id, CreateAcademicYear input, CancellationToken ct)
    {
        db.Add(new AcademicYear { Id = id, UniversityId = input.UniversityId, Name = input.Name.Trim(),
            StartsOn = input.StartsOn, EndsOn = input.EndsOn });
        return await Save(actor, id, "AcademicYear", "Create", ct);
    }

    // All changes to a year and its semesters acquire the same year lock before checking history.
    internal Task<AcademicYear?> LockYear(Guid id, CancellationToken ct) => db.Set<AcademicYear>()
        .FromSqlInterpolated($"SELECT * FROM [AcademicYears] WITH (UPDLOCK, ROWLOCK) WHERE [Id] = {id}")
        .SingleOrDefaultAsync(ct);

    public async Task<CalendarResult> UpdateYear(Guid actor, Guid id, PeriodInput? input, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var year = await LockYear(id, ct);
        if (year is null) return CalendarResult.Missing;
        if (input is null && year.ClosedAt.HasValue) return CalendarResult.Saved;
        if (year.IsReadOnly(Today)) return CalendarResult.ReadOnly;
        if (input is null) year.ClosedAt = clock.GetUtcNow();
        else
        {
            if (await db.Set<Semester>().AnyAsync(s => s.AcademicYearId == id &&
                (s.StartsOn < input.StartsOn || s.EndsOn > input.EndsOn), ct)) return CalendarResult.InvalidDates;
            year.Name = input.Name.Trim();
            year.StartsOn = input.StartsOn;
            year.EndsOn = input.EndsOn;
        }
        var result = await Save(actor, id, "AcademicYear", input is null ? "Close" : "Update", ct);
        if (result == CalendarResult.Saved) await tx.CommitAsync(ct);
        return result;
    }

    public async Task<CalendarResult> WriteSemester(Guid actor, Guid yearId, Guid id, PeriodInput input, bool create, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var year = await LockYear(yearId, ct);
        if (year is null) return CalendarResult.Missing;
        var semester = create ? new Semester { Id = id, AcademicYearId = yearId, Name = input.Name.Trim() }
            : await db.Set<Semester>().SingleOrDefaultAsync(s => s.Id == id && s.AcademicYearId == yearId, ct);
        if (semester is null) return CalendarResult.Missing;
        if (year.IsReadOnly(Today) || (!create && semester.EndsOn < Today)) return CalendarResult.ReadOnly;
        if (input.StartsOn < year.StartsOn || input.EndsOn > year.EndsOn) return CalendarResult.InvalidDates;
        semester.Name = input.Name.Trim();
        semester.StartsOn = input.StartsOn;
        semester.EndsOn = input.EndsOn;
        if (create) db.Add(semester);
        var result = await Save(actor, id, "Semester", create ? "Create" : "Update", ct);
        if (result == CalendarResult.Saved) await tx.CommitAsync(ct);
        return result;
    }

    private async Task<CalendarResult> Save(Guid actor, Guid id, string type, string action, CancellationToken ct)
    {
        db.Add(new OrganizationAudit { ActorId = actor, ResourceId = id, ResourceType = type, Action = action });
        try
        {
            await db.SaveChangesAsync(ct);
            return CalendarResult.Saved;
        }
        catch (DbUpdateException e) when (e.InnerException is SqlException { Number: 2601 or 2627 }) { return CalendarResult.Conflict; }
        catch (DbUpdateException e) when (e.InnerException is SqlException { Number: 547 }) { return CalendarResult.Missing; }
    }
}
