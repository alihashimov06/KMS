namespace KMS.Domain.Academic;

public sealed class AcademicYear
{
    public Guid Id { get; init; }
    public Guid UniversityId { get; init; }
    public required string Name { get; set; }
    public DateOnly StartsOn { get; set; }
    public DateOnly EndsOn { get; set; }
    public DateTimeOffset? ClosedAt { get; set; }

    public bool IsReadOnly(DateOnly today) => ClosedAt.HasValue || EndsOn < today;
}

public sealed class Semester
{
    public Guid Id { get; init; }
    public Guid AcademicYearId { get; init; }
    public required string Name { get; set; }
    public DateOnly StartsOn { get; set; }
    public DateOnly EndsOn { get; set; }
}
