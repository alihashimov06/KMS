using KMS.Domain.Academic;
using KMS.Domain.Teachers;
using KMS.Domain.WorkPlans;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace KMS.Infrastructure.WorkPlans;

internal sealed class WorkPlanConfiguration : IEntityTypeConfiguration<IndividualWorkPlan>
{
    public void Configure(EntityTypeBuilder<IndividualWorkPlan> plan)
    {
        plan.ToTable("IndividualWorkPlans");
        plan.HasIndex(p => new { p.TeacherId, p.AcademicYearId }).IsUnique();
        plan.HasOne<Teacher>().WithMany().HasForeignKey(p => p.TeacherId).OnDelete(DeleteBehavior.Restrict);
        plan.HasOne<AcademicYear>().WithMany().HasForeignKey(p => p.AcademicYearId).OnDelete(DeleteBehavior.Restrict);
        plan.Property(p => p.Status).HasConversion<string>().HasMaxLength(24);
        plan.Property(p => p.Version).IsConcurrencyToken();
        plan.OwnsMany(p => p.Activities, activity =>
        {
            activity.ToTable("WorkPlanActivities");
            activity.WithOwner().HasForeignKey("PlanId");
            activity.HasKey(a => a.Id);
            activity.Property(a => a.Category).HasMaxLength(16);
            activity.Property(a => a.Description).HasMaxLength(2000);
            activity.Property(a => a.PlannedResult).HasMaxLength(2000);
            activity.Property(a => a.ActualResult).HasMaxLength(2000);
        });
        plan.OwnsMany(p => p.History, history =>
        {
            history.ToTable("WorkPlanHistory");
            history.WithOwner().HasForeignKey("PlanId");
            history.HasKey(e => e.Id);
            history.HasIndex("PlanId", nameof(PlanEvent.Version)).IsUnique();
            history.Property(e => e.Status).HasConversion<string>().HasMaxLength(24);
            history.Property(e => e.Comment).HasMaxLength(2000);
        });
    }
}
