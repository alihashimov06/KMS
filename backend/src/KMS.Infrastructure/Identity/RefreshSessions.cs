using System.Security.Cryptography;
using System.Text;
using KMS.Application.Identity;
using KMS.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace KMS.Infrastructure.Identity;

public sealed record SessionGrant(ApplicationUser User, Guid SessionId, string Secret, DateTimeOffset ExpiresAt);

public sealed class RefreshSessions(KmsDbContext db, UserManager<ApplicationUser> users)
{
    public async Task<SessionGrant> StartAsync(ApplicationUser user, CancellationToken ct)
    {
        var session = new RefreshSession
        {
            Id = Guid.NewGuid(), UserId = user.Id, SecurityStamp = user.SecurityStamp!,
            ExpiresAt = DateTimeOffset.UtcNow.AddDays(7)
        };
        db.RefreshSessions.Add(session);
        var grant = AddCredential(session, user);
        await db.SaveChangesAsync(ct);
        return grant;
    }

    public Task<SessionGrant?> RotateAsync(string secret, CancellationToken ct) =>
        UseAsync(secret, logout: false, ct);

    public async Task RevokeAsync(string secret, CancellationToken ct) =>
        _ = await UseAsync(secret, logout: true, ct);

    private async Task<SessionGrant?> UseAsync(string secret, bool logout, CancellationToken ct)
    {
        if (secret.Length != 64) return null;
        var hash = Hash(secret);
        var sessionId = await db.RefreshCredentials.Where(t => t.Hash == hash)
            .Select(t => (Guid?)t.SessionId).SingleOrDefaultAsync(ct);
        if (sessionId is null) return null;

        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        // Serialize refresh and logout for the whole family, including requests using older credentials.
        var session = await db.RefreshSessions.FromSqlInterpolated(
            $"SELECT * FROM [RefreshSessions] WITH (UPDLOCK, ROWLOCK) WHERE [Id] = {sessionId.Value}")
            .SingleOrDefaultAsync(ct);
        var now = DateTimeOffset.UtcNow;
        if (session is null || session.RevokedAt.HasValue || session.ExpiresAt <= now) return null;

        var credential = await db.RefreshCredentials.SingleAsync(t => t.Hash == hash, ct);
        SessionGrant? grant = null;
        if (logout || credential.UsedAt.HasValue)
        {
            session.RevokedAt = now;
        }
        else
        {
            var user = await db.Users.AsNoTracking().SingleAsync(u => u.Id == session.UserId, ct);
            if (session.SecurityStamp != user.SecurityStamp ||
                !AccountAccess.CanSignIn(user.IsActive, await users.IsLockedOutAsync(user)))
                session.RevokedAt = now;
            else
            {
                credential.UsedAt = now;
                grant = AddCredential(session, user);
            }
        }
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return grant;
    }

    private SessionGrant AddCredential(RefreshSession session, ApplicationUser user)
    {
        var secret = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        db.RefreshCredentials.Add(new RefreshCredential { Hash = Hash(secret), SessionId = session.Id });
        return new SessionGrant(user, session.Id, secret, session.ExpiresAt);
    }

    private static string Hash(string value) => Convert.ToHexString(SHA256.HashData(Encoding.ASCII.GetBytes(value)));
}
