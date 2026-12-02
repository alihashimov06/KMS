using KMS.Application.Academic;
using KMS.Application.Research;
using KMS.Domain.Research;
using KMS.Infrastructure.Organization;
using KMS.Infrastructure.Persistence;
using KMS.Infrastructure.Teachers;
using Microsoft.EntityFrameworkCore;

namespace KMS.Infrastructure.Research;

public enum ActivityResult { Saved, Missing, Conflict, Invalid }

public sealed class ScientificActivities(KmsDbContext db, TeacherProfiles teachers)
{
    private IQueryable<Guid> TeacherIds(Guid actor, bool head) =>
        teachers.Visible(new TeacherAccess(actor, false, head)).Select(t => t.Id);

    public Task<List<AuthorName>> Authors(Guid actor, CancellationToken ct) =>
        teachers.Visible(new TeacherAccess(actor, false, true)).OrderBy(t => t.LastName).ThenBy(t => t.FirstName)
            .Select(t => new AuthorName(t.Id, (t.FirstName + t.LastName) == "" ? t.Email : t.FirstName + " " + t.LastName, t.ApplicationUserId == actor)).ToListAsync(ct);

    private static readonly StringComparer NameComparer = StringComparer.Create(System.Globalization.CultureInfo.GetCultureInfo("az-Latn-AZ"), true);
    private static string CleanName(string name) => string.Join(" ", name.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

    public async Task<List<string>> SuggestedNames(Guid actor, bool head, CancellationToken ct)
    {
        var department = await db.Users.Where(u => u.Id == actor).Select(u => u.DepartmentId).SingleAsync(ct);
        if (department == null) return [];
        var staff = await db.Users.Where(u => u.DepartmentId == department && u.IsActive && u.StaffName != null)
            .Select(u => u.StaffName!).ToListAsync(ct);
        var ids = TeacherIds(actor, head);
        var recorded = await db.Set<ScientificActivity>().Where(a => ids.Contains(a.TeacherId)).Select(a => a.ExternalCoauthors).ToListAsync(ct);
        return staff.Concat(recorded.SelectMany(n => n)).Where(n => !string.IsNullOrWhiteSpace(n)).Distinct(NameComparer).Order(NameComparer).ToList();
    }

    private async Task<List<ActivityInfo>> Records(Guid actor, bool head, CancellationToken ct)
    {
        var ids = TeacherIds(actor, head);
        var rows = await db.Set<ScientificActivity>().AsNoTracking().Where(a => ids.Contains(a.TeacherId)).ToListAsync(ct);
        return Catalog(rows, await Authors(actor, ct), head);
    }

    public Task<List<ActivityInfo>> PersonalCatalog(Guid actor, CancellationToken ct) => Records(actor, false, ct);

    public async Task<(ActivityResult Result, int Added)> Import(Guid actor, List<ScientificActivityInput> inputs, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, ct);
        var owner = await TeacherIds(actor, false).Select(id => (Guid?)id).SingleOrDefaultAsync(ct);
        if (owner == null) return (ActivityResult.Missing, 0);
        var existing = await db.Set<ScientificActivity>().AsNoTracking().Where(a => a.TeacherId == owner).ToListAsync(ct);
        var keys = existing.Select(PublicationKey).ToHashSet();
        var added = 0;
        foreach (var input in inputs)
        {
            var row = new ScientificActivity { Id = Guid.NewGuid(), TeacherId = owner.Value, Title = input.Title.Trim(),
                ActivityDate = input.ActivityDate, Category = input.Category, Organization = (input.Publisher ?? input.Organization)?.Trim() };
            if (row.ActivityDate == default || row.Category == "Project") return (ActivityResult.Invalid, 0);
            if (!keys.Add(PublicationKey(row))) continue;
            db.Add(row);
            var result = await Save(actor, row, input, "Import", ct);
            if (result != ActivityResult.Saved) return (result, 0);
            added++;
        }
        await tx.CommitAsync(ct);
        return (ActivityResult.Saved, added);
    }

    public static async Task<List<ActivityInfo>> DepartmentCatalog(KmsDbContext db, Guid department, CancellationToken ct)
    {
        var teachers = db.Set<KMS.Domain.Teachers.Teacher>().Where(t => t.DepartmentId == department);
        var authors = await teachers.Select(t => new AuthorName(t.Id, (t.FirstName + t.LastName) == "" ? t.Email : t.FirstName + " " + t.LastName, false)).ToListAsync(ct);
        var ids = teachers.Select(t => t.Id);
        var rows = await db.Set<ScientificActivity>().AsNoTracking().Where(a => ids.Contains(a.TeacherId)).ToListAsync(ct);
        return Catalog(rows, authors, true);
    }

    private static List<ActivityInfo> Catalog(List<ScientificActivity> rows, List<AuthorName> authors, bool combine)
    {
        var names = authors.ToDictionary(a => a.Id);
        return rows.OrderBy(a => a.Id).GroupBy(a => (PublicationKey(a), combine ? Guid.Empty : a.Id))
            .Select(g => {
                var a = g.First();
                var linked = g.SelectMany(row => row.CoauthorIds.Prepend(row.TeacherId)).Distinct()
                    .Where(names.ContainsKey).Select(id => names[id]).ToList();
                return new ActivityInfo(a.Id, a.TeacherId, a.Category, a.Title, a.ActivityDate, a.Organization, null, a.Description, a.Version)
                {
                    Authors = linked,
                    ExternalCoauthors = g.SelectMany(row => row.ExternalCoauthors).Except(linked.Select(n => n.Name), NameComparer).ToList()
                };
            }).OrderByDescending(a => a.ActivityDate).ThenBy(a => a.Id).ToList();
    }

    private static (string Category, string Title, DateOnly Date, string Publisher) PublicationKey(ScientificActivity a)
    {
        static string Normalize(string? value) => string.Join(" ", (value ?? "").Normalize()
            .Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)).ToUpper(System.Globalization.CultureInfo.GetCultureInfo("az-Latn-AZ"));
        return (a.Category, Normalize(a.Title), a.ActivityDate, Normalize(a.Organization));
    }

    public async Task<ActivityInfo?> Get(Guid actor, bool head, Guid id, CancellationToken ct)
    {
        var records = await Records(actor, head, ct);
        var result = records.Find(a => a.Id == id);
        if (result != null || !head) return result;
        var ids = TeacherIds(actor, true);
        var row = await db.Set<ScientificActivity>().AsNoTracking().SingleOrDefaultAsync(a => ids.Contains(a.TeacherId) && a.Id == id, ct);
        if (row == null) return null;
        // Resolve a teacher's original link to the shared entry with the same publication identity.
        var rows = await db.Set<ScientificActivity>().AsNoTracking().Where(a => ids.Contains(a.TeacherId) && a.Category == row.Category && a.ActivityDate == row.ActivityDate).ToListAsync(ct);
        var matching = rows.Where(a => PublicationKey(a) == PublicationKey(row)).Min(a => a.Id);
        return records.Find(a => a.Id == matching);
    }

    public async Task<CalendarPage<ActivityInfo>> List(Guid actor, bool head, Guid? teacherId, string? category,
        CalendarPaging paging, CancellationToken ct, Guid? coauthorId, DateOnly? publishedOn, DateOnly? from, DateOnly? to, string? coauthorName = null)
    {
        IEnumerable<ActivityInfo> rows = await Records(actor, head, ct);
        if (category != null) rows = rows.Where(a => a.Category == category);
        if (teacherId.HasValue) rows = rows.Where(a => a.Authors.Any(n => n.Id == teacherId));
        if (coauthorId.HasValue) rows = rows.Where(a => a.Authors.Count + a.ExternalCoauthors.Count > 1 && a.Authors.Any(n => n.Id == coauthorId));
        if (coauthorName != null) rows = rows.Where(a => a.ExternalCoauthors.Contains(coauthorName, NameComparer));
        if (publishedOn.HasValue) rows = rows.Where(a => a.ActivityDate == publishedOn);
        if (from.HasValue) rows = rows.Where(a => a.ActivityDate >= from);
        if (to.HasValue) rows = rows.Where(a => a.ActivityDate <= to);
        var filtered = rows.ToList();
        return new(filtered.Skip((paging.Page - 1) * paging.PageSize).Take(paging.PageSize).ToList(), paging.Page, paging.PageSize, filtered.Count);
    }

    public async Task<ActivityResult> Create(Guid actor, Guid id, ScientificActivityInput input, CancellationToken ct)
    {
        var owner = await TeacherIds(actor, false).Select(id => (Guid?)id).SingleOrDefaultAsync(ct);
        if (owner is null) return ActivityResult.Missing;
        var activity = new ScientificActivity { Id = id, TeacherId = owner.Value };
        db.Add(activity);
        return await Save(actor, activity, input, "Create", ct);
    }

    public async Task<ActivityResult> Update(Guid actor, Guid id, UpdateActivity input, CancellationToken ct)
    {
        var ids = TeacherIds(actor, false);
        var activity = await db.Set<ScientificActivity>().Where(a => ids.Contains(a.TeacherId)).SingleOrDefaultAsync(a => a.Id == id, ct);
        if (activity is null) return ActivityResult.Missing;
        if (activity.Version != input.Version) return ActivityResult.Conflict;
        activity.Version++;
        return await Save(actor, activity, input, "Update", ct);
    }

    private async Task<ActivityResult> Save(Guid actor, ScientificActivity activity, ScientificActivityInput input, string action, CancellationToken ct)
    {
        if (input.Category == "Project" && activity.Category != "Project") return ActivityResult.Invalid;
        if (input.CoauthorIds != null)
        {
            var coauthors = input.CoauthorIds.Where(id => id != activity.TeacherId).Distinct().ToList();
            if (await teachers.Visible(new TeacherAccess(actor, false, true)).CountAsync(t => coauthors.Contains(t.Id), ct) != coauthors.Count)
                return ActivityResult.Invalid;
            activity.CoauthorIds = coauthors;
        }
        if (input.ExternalCoauthors != null)
        {
            if (input.ExternalCoauthors.Any(n => string.IsNullOrWhiteSpace(n) || n.Length > 200))
                return ActivityResult.Invalid;
            activity.ExternalCoauthors = input.ExternalCoauthors.Select(CleanName).Distinct(NameComparer).ToList();
        }
        activity.Category = input.Category;
        activity.Title = input.Title.Trim();
        activity.ActivityDate = input.ActivityDate;
        activity.Organization = (input.Publisher ?? input.Organization)?.Trim();

        activity.Description = input.Description?.Trim();
        db.Add(new OrganizationAudit { ActorId = actor, ResourceId = activity.Id, ResourceType = "ScientificActivity", Action = action });
        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateConcurrencyException) { return ActivityResult.Conflict; }
        return ActivityResult.Saved;
    }
}
