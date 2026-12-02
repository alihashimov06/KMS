using KMS.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace KMS.Infrastructure.Identity;

public sealed class PasswordUpdates(KmsDbContext db, UserManager<ApplicationUser> users)
{
    public async Task<bool> ChangeAsync(Guid id, string current, string replacement, CancellationToken ct)
    {
        var user = await db.Users.SingleOrDefaultAsync(u => u.Id == id && u.IsActive, ct);
        return user is not null && await ApplyAsync(user, "PasswordChanged", () => users.ChangePasswordAsync(user, current, replacement), ct);
    }

    public async Task<bool> ResetAsync(string email, string token, string replacement, CancellationToken ct)
    {
        var user = await users.FindByEmailAsync(email);
        return user is { IsActive: true } && await ApplyAsync(user, "PasswordReset", () => users.ResetPasswordAsync(user, token, replacement), ct);
    }

    private async Task<bool> ApplyAsync(ApplicationUser user, string action, Func<Task<IdentityResult>> update, CancellationToken ct)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        // Keep the same session-before-user lock order as refresh. Failure rolls both changes back.
        await db.RefreshSessions.Where(s => s.UserId == user.Id && s.RevokedAt == null)
            .ExecuteUpdateAsync(set => set.SetProperty(s => s.RevokedAt, DateTimeOffset.UtcNow), ct);
        if (!(await update()).Succeeded) return false;
        db.AccountAudits.Add(new AccountAudit { AccountId = user.Id, ActorId = user.Id, Action = action });
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return true;
    }
}
