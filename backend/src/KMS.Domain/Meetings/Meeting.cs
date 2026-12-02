namespace KMS.Domain.Meetings;

public sealed class Meeting
{
    public Guid Id { get; init; }
    public Guid DepartmentId { get; init; }
    public required string Title { get; init; }
    public DateTimeOffset StartsAt { get; init; }
    public string? Minutes { get; set; }
    public int Version { get; set; } = 1;
    public List<AgendaItem> Agenda { get; } = [];
    public List<MeetingParticipant> Participants { get; } = [];
    public List<MeetingDecision> Decisions { get; } = [];
}

public sealed class AgendaItem
{
    public long Id { get; init; }
    public int Position { get; init; }
    public required string Topic { get; init; }
}

public sealed class MeetingParticipant
{
    public long Id { get; init; }
    public Guid AccountId { get; init; }
    public required string Attendance { get; set; }
}

public sealed class MeetingDecision
{
    public Guid Id { get; init; }
    public required string Text { get; set; }
}
