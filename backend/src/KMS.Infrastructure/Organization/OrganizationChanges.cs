using KMS.Domain.Organization;
using KMS.Infrastructure.Persistence;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace KMS.Infrastructure.Organization;

public sealed class OrganizationAudit
{
    public long Id { get; init; }
    public Guid ActorId { get; init; }
    public Guid ResourceId { get; init; }
    public required string ResourceType { get; init; }
    public required string Action { get; init; }
    public DateTimeOffset At { get; init; } = DateTimeOffset.UtcNow;
}

public enum ChangeResult { Saved, Missing, Conflict, InvalidParent }

public sealed class OrganizationChanges(KmsDbContext db)
{
    public Task<ChangeResult> CreateUniversity(Guid actor, Guid id, string name, CancellationToken ct) =>
        AddAsync(actor, id, new University { Id = id, Name = name.Trim() }, ct);

    public Task<ChangeResult> CreateFaculty(Guid actor, Guid id, Guid universityId, string name, CancellationToken ct) =>
        AddAsync(actor, id, new Faculty { Id = id, UniversityId = universityId, Name = name.Trim() }, ct);

    public Task<ChangeResult> CreateDepartment(Guid actor, Guid id, Guid facultyId, string name, CancellationToken ct) =>
        AddAsync(actor, id, new Department { Id = id, FacultyId = facultyId, Name = name.Trim() }, ct);

    private Task<ChangeResult> AddAsync<T>(Guid actor, Guid id, T entity, CancellationToken ct) where T : class
    {
        db.Add(entity);
        return SaveAsync(actor, id, typeof(T).Name, "Create", ct);
    }

    public async Task<ChangeResult> EditAsync<T>(Guid actor, Guid id, string? newName, CancellationToken ct) where T : class
    {
        var entity = await db.Set<T>().FindAsync([id], ct);
        if (entity is null) return ChangeResult.Missing;
        if (newName is null) db.Remove(entity);
        else db.Entry(entity).Property<string>("Name").CurrentValue = newName.Trim();
        return await SaveAsync(actor, id, typeof(T).Name, newName is null ? "Delete" : "Rename", ct);
    }

    private async Task<ChangeResult> SaveAsync(Guid actor, Guid id, string type, string action, CancellationToken ct)
    {
        db.Add(new OrganizationAudit { ActorId = actor, ResourceId = id, ResourceType = type, Action = action });
        try
        {
            await db.SaveChangesAsync(ct);
            return ChangeResult.Saved;
        }
        catch (DbUpdateConcurrencyException) { return ChangeResult.Conflict; }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 2601 or 2627 })
        {
            return ChangeResult.Conflict;
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 547 })
        {
            return action == "Create" ? ChangeResult.InvalidParent : ChangeResult.Conflict;
        }
    }
}
