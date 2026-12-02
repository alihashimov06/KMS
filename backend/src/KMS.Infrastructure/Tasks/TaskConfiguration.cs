using KMS.Domain.Meetings;
using KMS.Domain.Organization;
using KMS.Domain.Tasks;
using KMS.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace KMS.Infrastructure.Tasks;

internal sealed class TaskConfiguration : IEntityTypeConfiguration<TaskItem>
{
    public void Configure(EntityTypeBuilder<TaskItem> task)
    {
        task.ToTable("TaskItems", t => t.HasCheckConstraint("CK_TaskItems_Dates", "[DueOn] >= [StartsOn]"));
        task.HasOne<Department>().WithMany().HasForeignKey(t => t.DepartmentId).OnDelete(DeleteBehavior.Restrict);
        task.HasOne<MeetingDecision>().WithMany().HasForeignKey(t => t.DecisionId).OnDelete(DeleteBehavior.Restrict);
        task.HasOne<ApplicationUser>().WithMany().HasForeignKey(t => t.AssigneeId).OnDelete(DeleteBehavior.Restrict);
        task.HasIndex(t => new { t.DepartmentId, t.DueOn });
        task.Property(t => t.Title).HasMaxLength(200);
        task.Property(t => t.Description).HasMaxLength(4000);
        task.Property(t => t.Priority).HasMaxLength(8);
        task.Property(t => t.Status).HasConversion<string>().HasMaxLength(16);
        task.Property(t => t.Version).IsConcurrencyToken();
        task.OwnsMany(t => t.History, h =>
        {
            h.ToTable("TaskHistory");
            h.WithOwner().HasForeignKey("TaskId");
            h.HasKey(e => e.Id);
            h.HasIndex("TaskId", nameof(TaskEvent.Version)).IsUnique();
            h.Property(e => e.Status).HasConversion<string>().HasMaxLength(16);
            h.Property(e => e.Note).HasMaxLength(2000);
        });
    }
}
