namespace KMS.Domain.Notifications;

public sealed class Notification
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public Guid RecipientId { get; init; }
    public Guid DepartmentId { get; init; }
    public required string Kind { get; init; }
    public Guid ResourceId { get; init; }
    public int Version { get; init; }
    public required string Message { get; init; }
    public DateTimeOffset CreatedAt { get; init; }
    public DateTimeOffset? ReadAt { get; set; }
}
