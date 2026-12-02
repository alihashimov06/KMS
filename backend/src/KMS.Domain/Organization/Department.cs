namespace KMS.Domain.Organization;

public sealed class University
{
    public Guid Id { get; init; }
    public required string Name { get; set; }
}

public sealed class Faculty
{
    public Guid Id { get; init; }
    public Guid UniversityId { get; init; }
    public required string Name { get; set; }
}

public sealed class Department
{
    public Guid Id { get; init; }
    public Guid FacultyId { get; init; }
    public required string Name { get; set; }
}
