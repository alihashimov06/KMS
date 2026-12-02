using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace KMS.Application.Teachers;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public class TeacherDetails
{
    [Required, MaxLength(100)] public required string FirstName { get; init; }
    [Required, MaxLength(100)] public required string LastName { get; init; }
    [MaxLength(100)] public string? MiddleName { get; init; }
    [Required, EmailAddress, MaxLength(256)] public required string Email { get; init; }
    [Phone, MaxLength(32)] public string? PhoneNumber { get; init; }
    [MaxLength(120)] public string? AcademicDegree { get; init; }
    [MaxLength(120)] public string? AcademicTitle { get; init; }
    [Required, MaxLength(120)] public required string Position { get; init; }
    [Required, RegularExpression("^(Active|Inactive)$")] public required string EmploymentStatus { get; init; }
}

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed class CreateTeacher : TeacherDetails
{
    public required Guid DepartmentId { get; init; }
}

public sealed record TeacherProfile(Guid Id, Guid DepartmentId, string FirstName, string LastName, string? MiddleName,
    string Email, string? PhoneNumber, string? AcademicDegree, string? AcademicTitle, string Position,
    string EmploymentStatus, DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt);

public sealed record TeacherPage(List<TeacherProfile> Items, int Total, int Page, int PageSize);

public sealed class TeacherQuery
{
    public Guid? DepartmentId { get; init; }
    [MaxLength(200)] public string? Search { get; init; }
    [MaxLength(120)] public string? Position { get; init; }
    [RegularExpression("^(Active|Inactive)$")] public string? EmploymentStatus { get; init; }
    [RegularExpression("^(name|-name)$")] public string Sort { get; init; } = "name";
    [Range(1, 1000000)] public int Page { get; init; } = 1;
    [Range(1, 100)] public int PageSize { get; init; } = 25;
}
