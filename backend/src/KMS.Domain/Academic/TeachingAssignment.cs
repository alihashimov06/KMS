namespace KMS.Domain.Academic;

public sealed class StudentGroup
{
    public Guid Id { get; init; }
    public Guid DepartmentId { get; init; }
    public required string Code { get; init; }
}

public sealed class TeachingAssignment
{
    public Guid Id { get; init; }
    public Guid SemesterId { get; init; }
    public Guid SubjectId { get; set; }
    public Guid TeacherId { get; set; }
    public Guid GroupId { get; set; }
}
