using KMS.Application.Academic;
using KMS.Application.Meetings;
using KMS.Domain.Meetings;
using KMS.Infrastructure.Organization;
using KMS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace KMS.Infrastructure.Meetings;

public sealed record MeetingAccess(Guid Actor, bool Admin, bool Editor);
public enum MeetingResult { Saved, Missing, Conflict, Invalid }

public sealed class MeetingService(KmsDbContext db, OrganizationDirectory directory)
{
    private IQueryable<Meeting> Visible(MeetingAccess access)
    {
        var departments = directory.Departments(access.Actor, access.Admin).Select(d => d.Id);
        var rows = db.Set<Meeting>().Where(m => departments.Contains(m.DepartmentId));
        return access.Editor ? rows : rows.Where(m => m.Participants.Any(p => p.AccountId == access.Actor));
    }

    public async Task<CalendarPage<MeetingSummary>> List(MeetingAccess access, Guid? departmentId, CalendarPaging paging, CancellationToken ct)
    {
        var rows = Visible(access);
        if (departmentId.HasValue) rows = rows.Where(m => m.DepartmentId == departmentId);
        var total = await rows.CountAsync(ct);
        var items = await rows.OrderByDescending(m => m.StartsAt).ThenBy(m => m.Id)
            .Skip((paging.Page - 1) * paging.PageSize).Take(paging.PageSize)
            .Select(m => new MeetingSummary(m.Id, m.DepartmentId, m.Title, m.StartsAt, m.Version)).ToListAsync(ct);
        return new(items, paging.Page, paging.PageSize, total);
    }

    public Task<MeetingDetails?> Get(MeetingAccess access, Guid id, CancellationToken ct) =>
        Visible(access).Where(m => m.Id == id).AsSingleQuery().Select(m => new MeetingDetails(
            new MeetingSummary(m.Id, m.DepartmentId, m.Title, m.StartsAt, m.Version),
            m.Agenda.OrderBy(a => a.Position).Select(a => a.Topic).ToList(),
            m.Participants.OrderBy(p => p.AccountId).Select(p => new ParticipantInput(p.AccountId, p.Attendance)).ToList(),
            m.Minutes, m.Decisions.OrderBy(d => d.Id).Select(d => new DecisionInfo(d.Id, d.Text)).ToList()))
            .SingleOrDefaultAsync(ct);

    public async Task<MeetingResult> Create(MeetingAccess access, Guid id, CreateMeeting input, CancellationToken ct)
    {
        if (!await directory.Departments(access.Actor, access.Admin).AnyAsync(d => d.Id == input.DepartmentId, ct))
            return MeetingResult.Missing;
        db.Add(new Meeting { Id = id, Title = input.Title.Trim(), DepartmentId = input.DepartmentId, StartsAt = input.StartsAt.ToUniversalTime() });
        return await Save(access.Actor, id, "Create", ct);
    }

    private IQueryable<Meeting> Edit(MeetingAccess access, Guid id) => Visible(access).Where(m => m.Id == id).AsTracking();

    public async Task<MeetingResult> Agenda(MeetingAccess access, Guid id, AgendaInput input, CancellationToken ct)
    {
        var meeting = await Edit(access, id).Include(m => m.Agenda).SingleOrDefaultAsync(ct);
        if (meeting is null) return MeetingResult.Missing;
        if (input.Items.Any(i => i is null)) return MeetingResult.Invalid;
        meeting.Agenda.Clear();
        meeting.Agenda.AddRange(input.Items.Select((i, position) => new AgendaItem { Position = position, Topic = i.Topic.Trim() }));
        return await Commit(meeting, access, input.Version, "Agenda", ct);
    }

    public async Task<MeetingResult> Participants(MeetingAccess access, Guid id, ParticipantsInput input, CancellationToken ct)
    {
        var meeting = await Edit(access, id).Include(m => m.Participants).SingleOrDefaultAsync(ct);
        if (meeting is null) return MeetingResult.Missing;
        if (input.Participants.Any(p => p is null)) return MeetingResult.Invalid;
        var ids = input.Participants.Select(p => p.AccountId).ToHashSet();
        if (ids.Count != input.Participants.Count) return MeetingResult.Invalid;
        if (await db.Users.CountAsync(u => ids.Contains(u.Id) && u.DepartmentId == meeting.DepartmentId, ct) != ids.Count)
            return MeetingResult.Missing;
        meeting.Participants.RemoveAll(p => !ids.Contains(p.AccountId));
        var existing = meeting.Participants.ToDictionary(p => p.AccountId);
        foreach (var p in input.Participants)
        {
            if (existing.TryGetValue(p.AccountId, out var member)) member.Attendance = p.Attendance;
            else meeting.Participants.Add(new MeetingParticipant { AccountId = p.AccountId, Attendance = p.Attendance });
        }
        return await Commit(meeting, access, input.Version, "Participants", ct);
    }

    public async Task<MeetingResult> Minutes(MeetingAccess access, Guid id, MinutesInput input, CancellationToken ct)
    {
        var meeting = await Edit(access, id).SingleOrDefaultAsync(ct);
        if (meeting is null) return MeetingResult.Missing;
        meeting.Minutes = input.Text.Trim();
        return await Commit(meeting, access, input.Version, "Minutes", ct);
    }

    public async Task<MeetingResult> Decision(MeetingAccess access, Guid id, Guid decisionId, DecisionInput input, bool create, CancellationToken ct)
    {
        var meeting = await Edit(access, id).Include(m => m.Decisions).SingleOrDefaultAsync(ct);
        if (meeting is null) return MeetingResult.Missing;
        if (create)
        {
            var decision = new MeetingDecision { Id = decisionId, Text = input.Text.Trim() };
            db.Add(decision);
            meeting.Decisions.Add(decision);
        }
        else
        {
            var decision = meeting.Decisions.SingleOrDefault(d => d.Id == decisionId);
            if (decision is null) return MeetingResult.Missing;
            decision.Text = input.Text.Trim();
        }
        return await Commit(meeting, access, input.Version, "Decision", ct);
    }

    private async Task<MeetingResult> Commit(Meeting meeting, MeetingAccess access, int expected, string action, CancellationToken ct)
    {
        if (meeting.Version != expected) return MeetingResult.Conflict;
        meeting.Version++;
        return await Save(access.Actor, meeting.Id, action, ct);
    }

    private async Task<MeetingResult> Save(Guid actor, Guid id, string action, CancellationToken ct)
    {
        db.Add(new OrganizationAudit { ActorId = actor, ResourceId = id, ResourceType = "Meeting", Action = action });
        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateConcurrencyException) { return MeetingResult.Conflict; }
        catch (DbUpdateException e) when (e.InnerException is Microsoft.Data.SqlClient.SqlException { Number: 2601 or 2627 })
        { return MeetingResult.Conflict; }
        catch (DbUpdateException e) when (e.InnerException is Microsoft.Data.SqlClient.SqlException { Number: 547 })
        { return MeetingResult.Missing; }
        return MeetingResult.Saved;
    }
}
