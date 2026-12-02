using Microsoft.AspNetCore.Identity;

namespace KMS.Infrastructure.Identity;

public sealed class ApplicationUser : IdentityUser<Guid>
{
    public bool IsActive { get; set; } = true;
    public Guid? DepartmentId { get; set; }
    public DateOnly? BirthDate { get; set; }
    public DateOnly? EmploymentStart { get; set; }
    public string? StaffName { get; set; }
}
