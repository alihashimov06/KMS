using System.Data;
using System.Security.Claims;
using KMS.Application.Identity;
using KMS.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace KMS.Infrastructure.Identity;

public sealed class AdminBootstrap(KmsDbContext db, UserManager<ApplicationUser> users, RoleManager<IdentityRole<Guid>> roles)
{
    public async Task CreateAsync(string email, string password, CancellationToken ct)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        if (await users.Users.AnyAsync(ct))
            throw new InvalidOperationException("Bootstrap requires an empty account store.");

        var role = new IdentityRole<Guid>(AccountAccess.SuperAdmin);
        Ensure(await roles.CreateAsync(role));
        Ensure(await roles.AddClaimAsync(role, new Claim(AccountAccess.PermissionClaim, AccountAccess.ProfileRead)));
        var user = new ApplicationUser { UserName = email, Email = email };
        Ensure(await users.CreateAsync(user, password));
        Ensure(await users.AddToRoleAsync(user, AccountAccess.SuperAdmin));
        db.AccountAudits.Add(new AccountAudit { AccountId = user.Id, Action = "AdminBootstrapped" });
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
    }

    private static void Ensure(IdentityResult result)
    {
        if (!result.Succeeded)
            throw new InvalidOperationException(string.Join(", ", result.Errors.Select(e => e.Code)));
    }
}
