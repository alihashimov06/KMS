using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace KMS.Application.Subjects;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public class SubjectDetails : IValidatableObject
{
    [Required, MaxLength(40)] public required string Code { get; init; }
    [Required, MaxLength(200)] public required string Name { get; init; }
    public required decimal Credits { get; init; }
    [MaxLength(2000)] public string? Description { get; init; }
    public required bool IsActive { get; init; }

    public IEnumerable<ValidationResult> Validate(ValidationContext context)
    {
        if (Credits < 0 || Credits > 9999999.99m || decimal.Round(Credits, 2) != Credits)
            yield return new ValidationResult("Credits must be nonnegative and fit decimal(9,2).", [nameof(Credits)]);
    }
}

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed class CreateSubject : SubjectDetails
{
    public required Guid DepartmentId { get; init; }
}

public sealed class SubjectQuery
{
    public Guid? DepartmentId { get; init; }
    public bool? IsActive { get; init; }
    [MaxLength(200)] public string? Search { get; init; }
    [RegularExpression("^(name|-name|code|-code)$")] public string Sort { get; init; } = "name";
    [Range(1, 1000000)] public int Page { get; init; } = 1;
    [Range(1, 100)] public int PageSize { get; init; } = 25;
}

public sealed record SubjectInfo(Guid Id, Guid DepartmentId, string Code, string Name, decimal Credits,
    string? Description, bool IsActive);

public sealed record SubjectPage(List<SubjectInfo> Items, int Total, int Page, int PageSize);
