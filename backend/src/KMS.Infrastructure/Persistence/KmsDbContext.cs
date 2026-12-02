using KMS.Domain.Organization;
using KMS.Infrastructure.Documents;
using KMS.Domain.Academic;
using KMS.Infrastructure.Identity;
using KMS.Infrastructure.Meetings;
using KMS.Infrastructure.Organization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace KMS.Infrastructure.Persistence;

public sealed class KmsDbContext(DbContextOptions<KmsDbContext> options)
    : IdentityDbContext<ApplicationUser, IdentityRole<Guid>, Guid>(options)
{
    public DbSet<RefreshSession> RefreshSessions => Set<RefreshSession>();
    public DbSet<AccountAudit> AccountAudits => Set<AccountAudit>();
    public DbSet<RefreshCredential> RefreshCredentials => Set<RefreshCredential>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        base.OnModelCreating(model);
        model.ConfigureDocuments();
        var edition = model.Entity<KMS.Infrastructure.Workload.WorkloadEdition>();
        edition.HasKey(e => new { e.DepartmentId, e.YearId, e.Term, e.Level, e.Version });
        edition.Property(e => e.Term).HasMaxLength(8);
        edition.Property(e => e.Level).HasMaxLength(1);
        edition.Property(e => e.Hours).HasPrecision(20, 6);
        edition.HasOne<Department>().WithMany().HasForeignKey(e => e.DepartmentId).OnDelete(DeleteBehavior.Restrict);
        edition.HasOne<AcademicYear>().WithMany().HasForeignKey(e => e.YearId).OnDelete(DeleteBehavior.Restrict);
        model.Entity<KMS.Infrastructure.Workload.WorkloadFile>().HasOne<Department>().WithMany()
            .HasForeignKey(f => f.DepartmentId).OnDelete(DeleteBehavior.Restrict);
        var notification = model.Entity<KMS.Domain.Notifications.Notification>();
        notification.ToTable("Notifications");
        notification.Property(n => n.Kind).HasMaxLength(40);
        notification.Property(n => n.Message).HasMaxLength(512);
        notification.HasOne<ApplicationUser>().WithMany().HasForeignKey(n => n.RecipientId).OnDelete(DeleteBehavior.Restrict);
        notification.HasOne<Department>().WithMany().HasForeignKey(n => n.DepartmentId).OnDelete(DeleteBehavior.Restrict);
        notification.HasIndex(n => new { n.RecipientId, n.DepartmentId, n.CreatedAt });
        notification.HasIndex(n => new { n.RecipientId, n.ResourceId, n.Kind, n.Version }).IsUnique();
        model.ConfigureMeetings();
        var research = model.Entity<KMS.Domain.Research.ScientificActivity>();
        research.ToTable("ScientificActivities", t => t.HasCheckConstraint("CK_ScientificActivities_Category",
            "[Category] IN ('Article','Conference','Project','Grant','MethodicalGuide','MethodicalInstruction','TeachingAid','Book')"));
        research.HasOne<KMS.Domain.Teachers.Teacher>().WithMany().HasForeignKey(a => a.TeacherId).OnDelete(DeleteBehavior.Restrict);
        research.PrimitiveCollection(a => a.ExternalCoauthors).HasDefaultValueSql("N'[]'");
        research.PrimitiveCollection(a => a.CoauthorIds).HasDefaultValueSql("N'[]'");
        research.HasIndex(a => new { a.TeacherId, a.ActivityDate });
        research.Property(a => a.Category).HasMaxLength(32);
        research.Property(a => a.Title).HasMaxLength(300);
        research.Property(a => a.Organization).HasMaxLength(300);
        research.Property(a => a.Reference).HasMaxLength(500);
        research.Property(a => a.Description).HasMaxLength(4000);
        research.Property(a => a.Version).IsConcurrencyToken();
        model.ApplyConfiguration(new KMS.Infrastructure.Tasks.TaskConfiguration());
        model.ApplyConfiguration(new KMS.Infrastructure.WorkPlans.WorkPlanConfiguration());
        var group = model.Entity<StudentGroup>();
        group.ToTable("StudentGroups");
        group.Property(g => g.Code).HasMaxLength(80);
        group.HasIndex(g => new { g.DepartmentId, g.Code }).IsUnique();
        group.HasOne<Department>().WithMany().HasForeignKey(g => g.DepartmentId).OnDelete(DeleteBehavior.Restrict);
        var assignment = model.Entity<TeachingAssignment>();
        assignment.ToTable("TeachingAssignments");
        assignment.HasIndex(a => new { a.SemesterId, a.SubjectId, a.TeacherId, a.GroupId }).IsUnique();
        assignment.HasOne<Semester>().WithMany().HasForeignKey(a => a.SemesterId).OnDelete(DeleteBehavior.Restrict);
        assignment.HasOne<Subject>().WithMany().HasForeignKey(a => a.SubjectId).OnDelete(DeleteBehavior.Restrict);
        assignment.HasOne<KMS.Domain.Teachers.Teacher>().WithMany().HasForeignKey(a => a.TeacherId).OnDelete(DeleteBehavior.Restrict);
        assignment.HasOne<StudentGroup>().WithMany().HasForeignKey(a => a.GroupId).OnDelete(DeleteBehavior.Restrict);
        var subject = model.Entity<Subject>();
        subject.ToTable("Subjects", t => t.HasCheckConstraint("CK_Subjects_Credits", "[Credits] >= 0"));
        subject.Property(s => s.Code).HasMaxLength(40);
        subject.Property(s => s.Name).HasMaxLength(200);
        subject.Property(s => s.Description).HasMaxLength(2000);
        subject.Property(s => s.Credits).HasPrecision(9, 2);
        subject.Property<byte[]>("Version").IsRowVersion();
        subject.HasIndex(s => new { s.DepartmentId, s.Code }).IsUnique();
        subject.HasIndex(s => new { s.DepartmentId, s.Name });
        subject.HasOne<Department>().WithMany().HasForeignKey(s => s.DepartmentId).OnDelete(DeleteBehavior.Restrict);
        var year = model.Entity<AcademicYear>();
        year.ToTable("AcademicYears", t => t.HasCheckConstraint("CK_AcademicYears_Dates", "[StartsOn] <= [EndsOn]"));
        year.Property(y => y.Name).HasMaxLength(100);
        year.HasIndex(y => new { y.UniversityId, y.Name }).IsUnique();
        year.HasOne<University>().WithMany().HasForeignKey(y => y.UniversityId).OnDelete(DeleteBehavior.Restrict);
        var semester = model.Entity<Semester>();
        semester.ToTable("Semesters", t => t.HasCheckConstraint("CK_Semesters_Dates", "[StartsOn] <= [EndsOn]"));
        semester.Property(s => s.Name).HasMaxLength(100);
        semester.HasIndex(s => new { s.AcademicYearId, s.Name }).IsUnique();
        semester.HasOne<AcademicYear>().WithMany().HasForeignKey(s => s.AcademicYearId).OnDelete(DeleteBehavior.Restrict);
        model.ApplyConfiguration(new KMS.Infrastructure.Teachers.TeacherConfiguration());
        model.Entity<OrganizationAudit>().Property(a => a.Action).HasMaxLength(16);
        model.Entity<OrganizationAudit>().Property(a => a.ResourceType).HasMaxLength(32);
        model.Entity<OrganizationAudit>().HasIndex(a => new { a.ResourceId, a.At });
        model.Entity<AccountAudit>().Property(a => a.Action).HasMaxLength(64);
        model.Entity<AccountAudit>().HasIndex(a => new { a.AccountId, a.At });
        model.Entity<RefreshSession>().HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.UserId);
        model.Entity<RefreshCredential>().HasKey(x => x.Hash);
        model.Entity<RefreshCredential>().Property(x => x.Hash).IsUnicode(false).HasMaxLength(64);
        model.Entity<RefreshCredential>().HasOne<RefreshSession>().WithMany().HasForeignKey(x => x.SessionId);
        model.Entity<University>().Property(x => x.Name).HasMaxLength(200);
        model.Entity<University>().HasIndex(x => x.Name).IsUnique();
        model.Entity<Faculty>().Property(x => x.Name).HasMaxLength(200);
        model.Entity<Faculty>().HasIndex(x => new { x.UniversityId, x.Name }).IsUnique();
        model.Entity<Faculty>().HasOne<University>().WithMany().HasForeignKey(x => x.UniversityId).OnDelete(DeleteBehavior.Restrict);
        model.Entity<Department>().Property(x => x.Name).HasMaxLength(200);
        model.Entity<Department>().HasIndex(x => new { x.FacultyId, x.Name }).IsUnique();
        model.Entity<Department>().HasOne<Faculty>().WithMany().HasForeignKey(x => x.FacultyId).OnDelete(DeleteBehavior.Restrict);
        model.Entity<ApplicationUser>().HasOne<Department>().WithMany().HasForeignKey(x => x.DepartmentId).OnDelete(DeleteBehavior.Restrict);
        model.Entity<ApplicationUser>().HasIndex(x => x.NormalizedEmail).IsUnique();
    }
}

