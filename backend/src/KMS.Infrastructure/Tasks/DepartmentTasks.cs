using KMS.Application.Academic;
using KMS.Application.Tasks;
using KMS.Domain.Meetings;
using KMS.Domain.Tasks;
using KMS.Infrastructure.Academic;
using KMS.Infrastructure.Notifications;
using KMS.Infrastructure.Organization;
using KMS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace KMS.Infrastructure.Tasks;

public sealed record TaskAccess(Guid ActorId, bool Admin, bool Manager);
public enum TaskResult { Saved, Missing, InvalidDate, Conflict }

public sealed class DepartmentTasks(KmsDbContext db, OrganizationDirectory directory, AcademicCalendar calendar, TimeProvider clock, NotificationInbox inbox)
{
    private IQueryable<TaskItem> Visible(TaskAccess access)
    {
        var ids = directory.Departments(access.ActorId, access.Admin).Select(d => d.Id);
        var rows = db.Set<TaskItem>().Where(t => ids.Contains(t.DepartmentId));
        return access.Manager ? rows : rows.Where(t => t.AssigneeId == access.ActorId);
    }

    private Task<bool> ValidAssignee(Guid id, Guid department, CancellationToken ct) =>
        db.Users.AnyAsync(u => u.Id == id && u.IsActive && u.DepartmentId == department, ct);

    public Task<List<TaskAssignee>> Assignees(TaskAccess access, Guid departmentId, CancellationToken ct)
    {
        var departments = directory.Departments(access.ActorId, access.Admin).Select(d => d.Id);
        return db.Users.Where(u => u.IsActive && u.DepartmentId == departmentId && departments.Contains(departmentId))
            .OrderBy(u => u.Email).ThenBy(u => u.Id)
            .Select(u => new TaskAssignee(u.Id, u.Email!)).ToListAsync(ct);
    }

    private static TaskInfo Info(TaskItem t, DateOnly today) => new(t.Id, t.DepartmentId, t.DecisionId, t.AssigneeId,
        t.Title, t.Description, t.Priority, t.StartsOn, t.DueOn, t.Status.ToString(),
        t.Status != ExecutionStatus.Completed && t.DueOn < today, t.Version);

    public async Task<CalendarPage<TaskInfo>> List(TaskAccess access, TaskQuery q, CancellationToken ct)
    {
        var today = calendar.Today;
        var rows = Visible(access).AsNoTracking();
        if (q.DepartmentId.HasValue) rows = rows.Where(t => t.DepartmentId == q.DepartmentId);
        if (q.AssigneeId.HasValue) rows = rows.Where(t => t.AssigneeId == q.AssigneeId);
        if (q.DecisionId.HasValue) rows = rows.Where(t => t.DecisionId == q.DecisionId);
        if (q.Status != null)
        {
            var status = Enum.Parse<ExecutionStatus>(q.Status);
            rows = rows.Where(t => t.Status == status);
        }
        if (q.Overdue.HasValue) rows = rows.Where(t => (t.Status != ExecutionStatus.Completed && t.DueOn < today) == q.Overdue.Value);
        var total = await rows.CountAsync(ct);
        var items = await rows.OrderBy(t => t.DueOn).ThenBy(t => t.Id).Skip((q.Page - 1) * q.PageSize).Take(q.PageSize)
            .Select(t => new TaskInfo(t.Id, t.DepartmentId, t.DecisionId, t.AssigneeId, t.Title, t.Description,
                t.Priority, t.StartsOn, t.DueOn, t.Status.ToString(), t.Status != ExecutionStatus.Completed && t.DueOn < today, t.Version))
            .ToListAsync(ct);
        return new(items, q.Page, q.PageSize, total);
    }

    public async Task<TaskDetails?> Get(TaskAccess access, Guid id, CancellationToken ct)
    {
        var task = await Visible(access).AsNoTracking().Include(t => t.History).SingleOrDefaultAsync(t => t.Id == id, ct);
        return task is null ? null : new(Info(task, calendar.Today), task.History.OrderBy(e => e.Version)
            .Select(e => new TaskHistoryInfo(e.Version, e.ActorId, e.AssigneeId, e.DueOn, e.Status.ToString(), e.At, e.Note)).ToList(),
            await db.Users.Where(u => u.Id == task.AssigneeId).Select(u => u.Email).SingleOrDefaultAsync(ct));
    }

    public async Task<TaskResult> Create(TaskAccess access, Guid id, CreateTask input, CancellationToken ct)
    {
        if (!await directory.Departments(access.ActorId, access.Admin).AnyAsync(d => d.Id == input.DepartmentId, ct) ||
            !await ValidAssignee(input.AssigneeId, input.DepartmentId, ct)) return TaskResult.Missing;
        if (input.DecisionId.HasValue && !await db.Set<Meeting>().AnyAsync(m => m.DepartmentId == input.DepartmentId &&
            m.Decisions.Any(d => d.Id == input.DecisionId), ct)) return TaskResult.Missing;
        var start = input.StartsOn ?? calendar.Today;
        if (input.DueOn < start) return TaskResult.InvalidDate;
        var task = new TaskItem { Id = id, Title = input.Title.Trim(), Description = input.Description?.Trim(),
            DepartmentId = input.DepartmentId, DecisionId = input.DecisionId, AssigneeId = input.AssigneeId,
            StartsOn = start, DueOn = input.DueOn, Priority = input.Priority };
        db.Add(task);
        NotifyAssignee(task);
        return await Save(task, access.ActorId, null, ct);
    }

    public async Task<TaskResult> Assign(TaskAccess access, Guid id, TaskAssignmentInput input, CancellationToken ct)
    {
        var task = await Visible(access).AsTracking().SingleOrDefaultAsync(t => t.Id == id, ct);
        if (task is null) return TaskResult.Missing;
        if (task.Version != input.Version || task.Status == ExecutionStatus.Completed) return TaskResult.Conflict;
        if (input.DueOn < task.StartsOn) return TaskResult.InvalidDate;
        if (!await ValidAssignee(input.AssigneeId, task.DepartmentId, ct)) return TaskResult.Missing;
        var reassigned = task.AssigneeId != input.AssigneeId;
        task.AssigneeId = input.AssigneeId;
        task.DueOn = input.DueOn;
        task.Version++;
        if (reassigned) NotifyAssignee(task);
        return await Save(task, access.ActorId, null, ct);
    }

    public async Task<TaskResult> Progress(TaskAccess access, Guid id, TaskStatusInput input, CancellationToken ct)
    {
        var task = await Visible(access).AsTracking().SingleOrDefaultAsync(t => t.Id == id, ct);
        if (task is null) return TaskResult.Missing;
        if (task.Version != input.Version || !task.Advance(Enum.Parse<ExecutionStatus>(input.Status))) return TaskResult.Conflict;
        task.Version++;
        return await Save(task, access.ActorId, input.Note?.Trim(), ct);
    }

    private void NotifyAssignee(TaskItem task) => inbox.Add(task.AssigneeId, task.DepartmentId,
        "TaskAssigned", task.Id, task.Version, $"Sizə tapşırıq təyin edildi: {task.Title}");

    private async Task<TaskResult> Save(TaskItem task, Guid actor, string? note, CancellationToken ct)
    {
        task.History.Add(new TaskEvent { Version = task.Version, Status = task.Status, ActorId = actor,
            AssigneeId = task.AssigneeId, DueOn = task.DueOn, At = clock.GetUtcNow(), Note = note });
        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateConcurrencyException) { return TaskResult.Conflict; }
        catch (DbUpdateException e) when (e.InnerException is Microsoft.Data.SqlClient.SqlException { Number: 2601 or 2627 })
        { return TaskResult.Conflict; }
        catch (DbUpdateException e) when (e.InnerException is Microsoft.Data.SqlClient.SqlException { Number: 547 })
        { return TaskResult.Missing; }
        return TaskResult.Saved;
    }
}
