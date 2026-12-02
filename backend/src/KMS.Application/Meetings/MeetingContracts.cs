using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace KMS.Application.Meetings;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed class CreateMeeting
{
    public required Guid DepartmentId { get; init; }
    [Required, MaxLength(200)] public required string Title { get; init; }
    public required DateTimeOffset StartsAt { get; init; }
}

public sealed record TopicInput([Required, MaxLength(500)] string Topic);
public sealed record ParticipantInput(Guid AccountId, [Required, RegularExpression("^(Invited|Present|Absent)$")] string Attendance);
public sealed record AgendaInput([Range(1, int.MaxValue)] int Version, [Required] List<TopicInput> Items);
public sealed record ParticipantsInput([Range(1, int.MaxValue)] int Version, [Required] List<ParticipantInput> Participants);
public sealed record MinutesInput([Range(1, int.MaxValue)] int Version, [Required, MaxLength(30000)] string Text);
public sealed record DecisionInput([Range(1, int.MaxValue)] int Version, [Required, MaxLength(4000)] string Text);
public sealed record MeetingSummary(Guid Id, Guid DepartmentId, string Title, DateTimeOffset StartsAt, int Version);
public sealed record DecisionInfo(Guid Id, string Text);
public sealed record MeetingDetails(MeetingSummary Meeting, List<string> Agenda, List<ParticipantInput> Participants,
    string? Minutes, List<DecisionInfo> Decisions);
