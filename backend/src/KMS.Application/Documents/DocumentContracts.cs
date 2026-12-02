using System.ComponentModel.DataAnnotations;

namespace KMS.Application.Documents;

public sealed record DocumentSummary(Guid Id, string Title, string Category, string Status, Guid DepartmentId,
    Guid AuthorId, DateTimeOffset CreatedAt, int CurrentVersion);
public sealed record DocumentVersionInfo(int Number, string FileName, string ContentType, int Size,
    Guid UploadedBy, DateTimeOffset UploadedAt);
public sealed record DocumentDetails(DocumentSummary Document, List<DocumentVersionInfo> Versions, List<DocumentReviewInfo> ReviewHistory);
public sealed record DocumentReviewInfo(int Version, string Status, Guid ActorId, DateTimeOffset At, string? Comment);
public sealed record DocumentReviewInput([Range(1, int.MaxValue)] int ExpectedVersion);
public sealed record DocumentReturnInput([Range(1, int.MaxValue)] int ExpectedVersion, [Required, MaxLength(2000)] string Comment);
public sealed record DocumentFile(string FileName, string ContentType, byte[] Content);
