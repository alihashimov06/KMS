using KMS.Application.Academic;
using KMS.Application.WorkPlans;
using KMS.Domain.Organization;
using KMS.Domain.Teachers;
using KMS.Domain.WorkPlans;
using KMS.Infrastructure.Academic;
using KMS.Infrastructure.Persistence;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace KMS.Infrastructure.WorkPlans;

public enum PlanResult { Saved, Missing, Conflict, Forbidden, ReadOnly }

public sealed class WorkPlanService(KmsDbContext db, AcademicCalendar calendar, TimeProvider clock)
{
    private IQueryable<Teacher> DepartmentTeachers(Guid actor) =>
        db.Set<Teacher>().Where(t => db.Users.Any(u => u.Id == actor && u.DepartmentId == t.DepartmentId));

    private IQueryable<IndividualWorkPlan> Visible(Guid actor, bool head)
    {
        var teachers = DepartmentTeachers(actor);
        if (!head) teachers = teachers.Where(t => t.ApplicationUserId == actor);
        var ids = teachers.Select(t => t.Id);
        return db.Set<IndividualWorkPlan>().Where(p => ids.Contains(p.TeacherId));
    }

    private static PlanSummary Summary(IndividualWorkPlan p) =>
        new(p.Id, p.TeacherId, p.AcademicYearId, p.Status.ToString(), p.Version);

    public async Task<CalendarPage<PlanSummary>> List(Guid actor, bool head, Guid? yearId, CalendarPaging paging, CancellationToken ct)
    {
        var rows = Visible(actor, head).AsNoTracking();
        if (yearId.HasValue) rows = rows.Where(p => p.AcademicYearId == yearId);
        var total = await rows.CountAsync(ct);
        var page = await rows.OrderBy(p => p.Id).Skip((paging.Page - 1) * paging.PageSize).Take(paging.PageSize).ToListAsync(ct);
        return new(page.Select(Summary).ToList(), paging.Page, paging.PageSize, total);
    }

    public async Task<PlanDetails?> Get(Guid actor, bool head, Guid id, CancellationToken ct)
    {
        var plan = await Visible(actor, head).AsNoTracking().Include(p => p.Activities).Include(p => p.History)
            .AsSingleQuery().SingleOrDefaultAsync(p => p.Id == id, ct);
        return plan is null ? null : new(Summary(plan),
            plan.Activities.OrderBy(a => a.Position).Select(a => new ActivityInput(a.Category, a.Description, a.PlannedResult, a.ActualResult)).ToList(),
            plan.History.OrderBy(e => e.Version).Select(e => new HistoryItem(e.Version, e.Status.ToString(), e.ActorId, e.At, e.Comment)).ToList());
    }

    public async Task<PlanResult> Create(Guid actor, Guid yearId, Guid id, Guid? teacherId, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var year = await calendar.LockYear(yearId, ct);
        if (year is null) return PlanResult.Missing;
        var teacher = await (from t in DepartmentTeachers(actor)
                             join d in db.Set<Department>() on t.DepartmentId equals d.Id
                             join f in db.Set<Faculty>() on d.FacultyId equals f.Id
                             where (teacherId.HasValue ? t.Id == teacherId : t.ApplicationUserId == actor) && f.UniversityId == year.UniversityId
                             select t).SingleOrDefaultAsync(ct);
        if (teacher is null) return PlanResult.Missing;
        if (year.IsReadOnly(calendar.Today)) return PlanResult.ReadOnly;
        var plan = new IndividualWorkPlan { Id = id, TeacherId = teacher.Id, AcademicYearId = yearId };
        db.Add(plan);
        AddEvent(plan, actor, null);
        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateException e) when (e.InnerException is SqlException { Number: 2601 or 2627 }) { return PlanResult.Conflict; }
        await tx.CommitAsync(ct);
        return PlanResult.Saved;
    }

    public async Task<PlanResult> Modify(Guid actor, bool head, Guid id, int version, PlanStatus? next,
        List<ActivityInput>? activities, string? comment, CancellationToken ct, bool delete = false)
    {
        bool review = next is PlanStatus.Approved or PlanStatus.ReturnedForRevision;
        var rows = Visible(actor, head).Where(p => p.Id == id);
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var yearId = await rows.Select(p => (Guid?)p.AcademicYearId).SingleOrDefaultAsync(ct);
        if (yearId is null) return PlanResult.Missing;
        var year = await calendar.LockYear(yearId.Value, ct);
        var plan = await rows.Include(p => p.Activities).SingleOrDefaultAsync(ct);
        if (plan is null || year is null) return PlanResult.Missing;
        if (review && await db.Set<Teacher>().AnyAsync(t => t.Id == plan.TeacherId && t.ApplicationUserId == actor, ct))
            return PlanResult.Forbidden;
        if (year.IsReadOnly(calendar.Today)) return PlanResult.ReadOnly;
        if (plan.Version != version) return PlanResult.Conflict;
        if (activities is not null)
        {
            if (!plan.CanEdit) return PlanResult.Conflict;
            plan.Activities.Clear();
            plan.Activities.AddRange(activities.Select((a, i) => new WorkPlanActivity
            {
                Position = i, Category = a.Category, Description = a.Description.Trim(),
                PlannedResult = a.PlannedResult.Trim(), ActualResult = a.ActualResult?.Trim()
            }));
            plan.RecordEdit();
        }
        else if (delete)
        {
            if (!plan.CanEdit) return PlanResult.Conflict;
            db.Remove(plan);
        }
        else if (next is null || !plan.TryTransition(next.Value)) return PlanResult.Conflict;
        if (!delete) AddEvent(plan, actor, comment?.Trim());
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return PlanResult.Saved;
    }

    private void AddEvent(IndividualWorkPlan plan, Guid actor, string? comment) =>
        plan.History.Add(new PlanEvent { Version = plan.Version, Status = plan.Status, ActorId = actor,
            At = clock.GetUtcNow(), Comment = comment });
}
