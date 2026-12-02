namespace KMS.Application.Notifications;

public sealed record NotificationInfo(Guid Id, string Kind, Guid ResourceId, int Version, string Message,
    DateTimeOffset CreatedAt, DateTimeOffset? ReadAt);
