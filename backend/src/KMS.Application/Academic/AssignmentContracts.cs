using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace KMS.Application.Academic;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record GroupInput([Required, MaxLength(80)] string Code, Guid DepartmentId);

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed class AssignmentInput
{
    public required Guid SubjectId { get; init; }
    public required Guid TeacherId { get; init; }
    public required Guid GroupId { get; init; }
}

public sealed record GroupInfo(Guid Id, Guid DepartmentId, string Code);
public sealed record AssignmentInfo(Guid Id, Guid SemesterId, Guid SubjectId, Guid TeacherId, Guid GroupId);
