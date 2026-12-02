namespace KMS.Domain.Documents;

public sealed class Document
{
    public Guid Id { get; init; }
    public Guid DepartmentId { get; init; }
    public Guid AuthorId { get; init; }
    public required string Title { get; init; }
    public required string Category { get; init; }
    public string Status { get; init; } = "Draft";
    public DateTimeOffset CreatedAt { get; init; }
    public int CurrentVersion { get; set; } = 1;
    public List<DocumentVersion> Versions { get; } = [];
}

public sealed class DocumentVersion
{
    public Guid DocumentId { get; init; }
    public int Number { get; init; }
    public Guid UploadedBy { get; init; }
    public DateTimeOffset UploadedAt { get; init; }
    public required string FileName { get; init; }
    public required string ContentType { get; init; }
    public required byte[] Content { get; init; }
    public List<DocumentReviewEvent> ReviewEvents { get; } = [];
}

public sealed class DocumentReviewEvent
{
    public long Id { get; init; }
    public Guid DocumentId { get; init; }
    public int Version { get; init; }
    public required string Status { get; init; }
    public Guid ActorId { get; init; }
    public DateTimeOffset At { get; init; }
    public string? Comment { get; init; }
}
