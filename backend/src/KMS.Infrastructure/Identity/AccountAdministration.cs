using System.Data;
using System.Security.Claims;
using KMS.Application.Identity;
using KMS.Domain.Organization;
using KMS.Domain.Teachers;
using KMS.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace KMS.Infrastructure.Identity;

public sealed class AccountAudit
{
    public long Id { get; init; }
    public required Guid AccountId { get; init; }
    public Guid? ActorId { get; init; }
    public required string Action { get; init; }
    public DateTimeOffset At { get; init; } = DateTimeOffset.UtcNow;
}

public enum AccountResult { Saved, Invalid, Missing, Conflict }

public sealed class AccountAdministration(KmsDbContext db, UserManager<ApplicationUser> users, RoleManager<IdentityRole<Guid>> roles)
{
    public async Task<(AccountResult Result, Guid? Id)> SaveAsync(Guid actor, Guid? id, string? email,
        Guid department, string roleName, bool active, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var result = await SaveAccount(actor, id, email, department, roleName, active, ct);
        if (result.Result == AccountResult.Saved) await tx.CommitAsync(ct);
        return result;
    }

    public async Task<(AccountResult Result, Guid? Id)> AddStaff(Guid actor, string firstName, string lastName,
        string email, string roleName, CancellationToken ct)
    {
        if (roleName is not ("Teacher" or "DepartmentSecretary")) return (AccountResult.Invalid, null);
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var department = await db.Users.Where(u => u.Id == actor).Select(u => u.DepartmentId).SingleAsync(ct);
        if (!department.HasValue) return (AccountResult.Missing, null);
        var result = await SaveAccount(actor, null, email, department.Value, roleName, true, ct);
        if (result.Result != AccountResult.Saved) return result;
        var user = await users.FindByIdAsync(result.Id!.Value.ToString());
        user!.StaffName = firstName + " " + lastName;
        if (roleName == "Teacher")
        {
            var profiles = await db.Set<Teacher>().Where(t => t.DepartmentId == department && t.Email == email)
                .Take(2).ToListAsync(ct);
            if (profiles.Count > 1 || profiles.FirstOrDefault()?.ApplicationUserId != null)
                return (AccountResult.Conflict, null);
            var teacher = profiles.SingleOrDefault();
            if (teacher == null)
            {
                teacher = new Teacher { Id = Guid.NewGuid(), DepartmentId = department.Value, Email = email,
                    FirstName = firstName, LastName = lastName, Position = "Müəllim", EmploymentStatus = "Active",
                    CreatedAt = DateTimeOffset.UtcNow };
                db.Add(teacher);
            }
            teacher.ApplicationUserId = user.Id;
            teacher.UpdatedAt = DateTimeOffset.UtcNow;
        }
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return result;
    }

    private async Task<(AccountResult Result, Guid? Id)> SaveAccount(Guid actor, Guid? id, string? email,
        Guid department, string roleName, bool active, CancellationToken ct)
    {
        if (roleName is not ("DepartmentHead" or "DepartmentSecretary" or "Teacher"))
            return (AccountResult.Invalid, null);
        if (!await db.Set<Department>().AnyAsync(d => d.Id == department, ct))
            return (AccountResult.Invalid, null);
        var role = await roles.FindByNameAsync(roleName);
        if (role is null)
        {
            role = new IdentityRole<Guid>(roleName);
            if (!(await roles.CreateAsync(role)).Succeeded ||
                !(await roles.AddClaimAsync(role, new Claim(AccountAccess.PermissionClaim, AccountAccess.ProfileRead))).Succeeded)
                return (AccountResult.Conflict, null);
        }

        ApplicationUser user;
        if (id is null)
        {
            user = new ApplicationUser { UserName = email, Email = email, DepartmentId = department, IsActive = active };
            if (!(await users.CreateAsync(user)).Succeeded) return (AccountResult.Conflict, null);
        }
        else
        {
            var existing = await users.FindByIdAsync(id.Value.ToString());
            if (existing is null) return (AccountResult.Missing, null);
            if (await users.IsInRoleAsync(existing, AccountAccess.SuperAdmin)) return (AccountResult.Invalid, null);
            user = existing;
            var previous = await users.GetRolesAsync(user);
            if (!previous.Contains(roleName) || previous.Count != 1)
            {
                if (!(await users.RemoveFromRolesAsync(user, previous)).Succeeded) return (AccountResult.Conflict, null);
            }
            else if (user.DepartmentId == department && user.IsActive == active)
                return (AccountResult.Saved, id);
            user.DepartmentId = department;
            user.IsActive = active;
            if (!(await users.UpdateSecurityStampAsync(user)).Succeeded) return (AccountResult.Conflict, null);
        }
        if (!await users.IsInRoleAsync(user, roleName) && !(await users.AddToRoleAsync(user, roleName)).Succeeded)
            return (AccountResult.Conflict, null);
        db.AccountAudits.Add(new AccountAudit { AccountId = user.Id, ActorId = actor,
            Action = id is null ? "AccountCreated" : "AccountAccessChanged" });
        await db.SaveChangesAsync(ct);

        return (AccountResult.Saved, user.Id);
    }
}
