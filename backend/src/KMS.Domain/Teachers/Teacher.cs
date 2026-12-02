namespace KMS.Domain.Teachers;

public sealed class Teacher
{
    public Guid Id { get; init; }
    public Guid DepartmentId { get; init; }
    public Guid? ApplicationUserId { get; set; }
    public string FirstName { get; set; } = "";
    public string LastName { get; set; } = "";
    public string? MiddleName { get; set; }
    public string Email { get; set; } = "";
    public string? PhoneNumber { get; set; }
    public string? AcademicDegree { get; set; }
    public string? AcademicTitle { get; set; }
    public string Position { get; set; } = "";
    public string EmploymentStatus { get; set; } = "";
    public DateTimeOffset CreatedAt { get; init; }
    public DateTimeOffset UpdatedAt { get; set; }
    public DateOnly? BirthDate { get; set; }
    public DateOnly? EmploymentStart { get; set; }
}
