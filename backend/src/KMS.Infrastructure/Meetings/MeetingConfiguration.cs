using KMS.Domain.Meetings;
using KMS.Domain.Organization;
using KMS.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace KMS.Infrastructure.Meetings;

internal sealed class MeetingConfiguration : IEntityTypeConfiguration<Meeting>
{
    public void Configure(EntityTypeBuilder<Meeting> meeting)
    {
        meeting.ToTable("Meetings");
        meeting.HasOne<Department>().WithMany().HasForeignKey(m => m.DepartmentId).OnDelete(DeleteBehavior.Restrict);
        meeting.HasIndex(m => new { m.DepartmentId, m.StartsAt });
        meeting.Property(m => m.Title).HasMaxLength(200);
        meeting.Property(m => m.Version).IsConcurrencyToken();
        meeting.HasMany(m => m.Agenda).WithOne().HasForeignKey("MeetingId").IsRequired();
        meeting.HasMany(m => m.Participants).WithOne().HasForeignKey("MeetingId").IsRequired();
        meeting.HasMany(m => m.Decisions).WithOne().HasForeignKey("MeetingId").IsRequired();
    }
}

internal static class MeetingMappings
{
    public static void ConfigureMeetings(this ModelBuilder model)
    {
        model.ApplyConfiguration(new MeetingConfiguration());
        model.Entity<AgendaItem>().ToTable("MeetingAgenda").Property(a => a.Topic).HasMaxLength(500);
        var participant = model.Entity<MeetingParticipant>();
        participant.ToTable("MeetingParticipants");
        participant.Property(p => p.Attendance).HasMaxLength(8);
        participant.HasOne<ApplicationUser>().WithMany().HasForeignKey(p => p.AccountId).OnDelete(DeleteBehavior.Restrict);
        participant.HasIndex("MeetingId", nameof(MeetingParticipant.AccountId)).IsUnique();
        model.Entity<MeetingDecision>().ToTable("MeetingDecisions").Property(d => d.Text).HasMaxLength(4000);
    }
}
