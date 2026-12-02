namespace KMS.Infrastructure.Identity;

public sealed class RefreshSession
{
    public Guid Id { get; init; }
    public Guid UserId { get; init; }
    public required string SecurityStamp { get; init; }
    public DateTimeOffset ExpiresAt { get; init; }
    public DateTimeOffset? RevokedAt { get; set; }
}

public sealed class RefreshCredential
{
    public required string Hash { get; init; }
    public Guid SessionId { get; init; }
    public DateTimeOffset? UsedAt { get; set; }
}
