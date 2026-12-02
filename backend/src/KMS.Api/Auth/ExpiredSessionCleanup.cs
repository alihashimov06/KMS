using KMS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace KMS.Api.Auth;

public sealed class ExpiredSessionCleanup(IServiceScopeFactory scopes, ILogger<ExpiredSessionCleanup> logger)
    : BackgroundService
{
    public static Task<int> DeleteExpiredAsync(KmsDbContext db, DateTimeOffset now, CancellationToken ct)
    {
        var cutoff = now.AddDays(-30);
        return db.RefreshSessions.Where(s => s.ExpiresAt <= cutoff).ExecuteDeleteAsync(ct);
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromDays(1));
        do
        {
            try
            {
                using var scope = scopes.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<KmsDbContext>();
                var count = await DeleteExpiredAsync(db, DateTimeOffset.UtcNow, stoppingToken);
                logger.LogInformation("Removed {Count} expired sign-in sessions.", count);
            }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                logger.LogError(ex, "Expired session cleanup failed.");
            }
        } while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}
