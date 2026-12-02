using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace KMS.Application.Academic;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public class PeriodInput : IValidatableObject
{
    [Required, MaxLength(100)] public required string Name { get; init; }
    public required DateOnly StartsOn { get; init; }
    public required DateOnly EndsOn { get; init; }

    public IEnumerable<ValidationResult> Validate(ValidationContext context)
    {
        if (EndsOn < StartsOn)
            yield return new ValidationResult("End date must be on or after start date.", [nameof(EndsOn)]);
    }
}

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed class CreateAcademicYear : PeriodInput
{
    public required Guid UniversityId { get; init; }
}

public sealed record AcademicYearInfo(Guid Id, Guid UniversityId, string Name, DateOnly StartsOn, DateOnly EndsOn,
    DateTimeOffset? ClosedAt, bool IsReadOnly);
public sealed record SemesterInfo(Guid Id, Guid AcademicYearId, string Name, DateOnly StartsOn, DateOnly EndsOn);
public sealed record CalendarPage<T>(List<T> Items, int Page, int PageSize, int Total);
public sealed class CalendarPaging
{
    [Range(1, 1000000)] public int Page { get; init; } = 1;
    [Range(1, 100)] public int PageSize { get; init; } = 25;
}
