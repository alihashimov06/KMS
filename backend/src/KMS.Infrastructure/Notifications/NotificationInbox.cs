using KMS.Application.Academic;
using KMS.Application.Notifications;
using KMS.Domain.Notifications;
using KMS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace KMS.Infrastructure.Notifications;

public sealed record NoticeRecipient(Guid Id, string Name, string Email);

public sealed class NotificationInbox(KmsDbContext db, TimeProvider clock)
{
    public void Add(Guid recipient, Guid department, string kind, Guid resource, int version, string message)
    {
        db.Add(new Notification { RecipientId = recipient, DepartmentId = department, Kind = kind,
            ResourceId = resource, Version = version, Message = message, CreatedAt = clock.GetUtcNow() });
    }

    private IQueryable<KMS.Infrastructure.Identity.ApplicationUser> Active(Guid actor, Guid department) =>
        db.Users.Where(u => u.DepartmentId == department && u.IsActive && u.Id != actor);

    private IQueryable<NoticeRecipient> Recipients(Guid actor, Guid department) =>
        from u in Active(actor, department)
        join t in db.Set<KMS.Domain.Teachers.Teacher>().Where(t => t.DepartmentId == department)
            on (Guid?)u.Id equals t.ApplicationUserId into profiles
        from profile in profiles.DefaultIfEmpty()
        orderby u.Email
        select new NoticeRecipient(u.Id,
            profile != null ? (profile.FirstName + " " + profile.LastName).Trim() : u.StaffName ?? "", u.Email!);

    private Task<Guid?> Department(Guid actor, CancellationToken ct) =>
        db.Users.Where(u => u.Id == actor && u.IsActive).Select(u => u.DepartmentId).SingleOrDefaultAsync(ct);

    public async Task<List<NoticeRecipient>> Choices(Guid actor, CancellationToken ct)
    {
        var department = await Department(actor, ct);
        return department == null ? [] : await Recipients(actor, department.Value).ToListAsync(ct);
    }

    public async Task<int?> Send(Guid actor, bool all, Guid[] selected, string message, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, ct);
        var department = await Department(actor, ct);
        if (department == null) return null;
        var query = Active(actor, department.Value);
        if (!all) query = query.Where(r => selected.Contains(r.Id));
        var recipients = await query.Select(r => r.Id).Distinct().ToListAsync(ct);
        if (!all && recipients.Count != selected.Distinct().Count()) return null;
        var announcement = Guid.NewGuid();
        foreach (var id in recipients)
            Add(id, department.Value, "DepartmentAnnouncement", announcement, 1, message.Trim());
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return recipients.Count;
    }

    private IQueryable<Notification> Mine(Guid actor) => db.Set<Notification>().Where(n =>
        n.Kind != "TaskAssigned" && n.RecipientId == actor && db.Users.Any(u => u.Id == actor && u.DepartmentId == n.DepartmentId));

    public async Task<CalendarPage<NotificationInfo>> List(Guid actor, CalendarPaging paging, bool unreadOnly, CancellationToken ct)
    {
        var rows = Mine(actor);
        if (unreadOnly) rows = rows.Where(n => n.ReadAt == null);
        var count = await rows.CountAsync(ct);
        var items = await rows.OrderByDescending(n => n.CreatedAt).ThenByDescending(n => n.Id)
            .Skip((paging.Page - 1) * paging.PageSize).Take(paging.PageSize)
            .Select(n => new NotificationInfo(n.Id, n.Kind, n.ResourceId, n.Version, n.Message, n.CreatedAt, n.ReadAt))
            .ToListAsync(ct);
        return new(items, paging.Page, paging.PageSize, count);
    }

    public async Task<bool> MarkRead(Guid actor, Guid id, CancellationToken ct)
    {
        var row = Mine(actor).Where(n => n.Id == id);
        var now = clock.GetUtcNow();
        return await row.Where(n => n.ReadAt == null).ExecuteUpdateAsync(s => s.SetProperty(n => n.ReadAt, now), ct) > 0
            || await row.AnyAsync(ct);
    }
}
