using KMS.Domain.Organization;
using KMS.Domain.Teachers;
using KMS.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace KMS.Infrastructure.Teachers;

internal sealed class TeacherConfiguration : IEntityTypeConfiguration<Teacher>
{
    public void Configure(EntityTypeBuilder<Teacher> b)
    {
        b.ToTable("Teachers", t => t.HasCheckConstraint("CK_Teachers_EmploymentStatus", "[EmploymentStatus] IN ('Active', 'Inactive')"));
        b.HasOne<Department>().WithMany().HasForeignKey(x => x.DepartmentId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<ApplicationUser>().WithOne().HasForeignKey<Teacher>(x => x.ApplicationUserId).OnDelete(DeleteBehavior.SetNull);
        b.HasIndex(x => new { x.DepartmentId, x.Email }).IsUnique();
        b.HasIndex(x => new { x.DepartmentId, x.LastName, x.FirstName });
        b.Property(x => x.FirstName).HasMaxLength(100);
        b.Property(x => x.LastName).HasMaxLength(100);
        b.Property(x => x.MiddleName).HasMaxLength(100);
        b.Property(x => x.Email).HasMaxLength(256);
        b.Property(x => x.PhoneNumber).HasMaxLength(32);
        b.Property(x => x.AcademicTitle).HasMaxLength(120);
        b.Property(x => x.AcademicDegree).HasMaxLength(120);
        b.Property(x => x.Position).HasMaxLength(120);
        b.Property(x => x.EmploymentStatus).HasMaxLength(8);
        b.Property(x => x.UpdatedAt).IsConcurrencyToken();
    }
}
