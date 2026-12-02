using KMS.Application.Identity;
using KMS.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;

namespace KMS.Api.Auth;

public sealed class PasswordLogin(UserManager<ApplicationUser> users, SignInManager<ApplicationUser> signIn,
    RefreshSessions sessions)
{
    public async Task<SessionGrant?> AuthenticateAsync(string email, string password, CancellationToken ct)
    {
        var user = await users.FindByEmailAsync(email);
        if (user is null || !AccountAccess.CanSignIn(user.IsActive, await users.IsLockedOutAsync(user)))
            return null;

        var result = await signIn.CheckPasswordSignInAsync(user, password, lockoutOnFailure: true);
        return result.Succeeded ? await sessions.StartAsync(user, ct) : null;
    }
}
