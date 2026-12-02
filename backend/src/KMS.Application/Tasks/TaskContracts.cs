using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace KMS.Application.Tasks;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed class CreateTask
{
    public required Guid DepartmentId { get; init; }
    public Guid? DecisionId { get; init; }
    public required Guid AssigneeId { get; init; }
    [Required, MaxLength(200)] public required string Title { get; init; }
    [MaxLength(4000)] public string? Description { get; init; }
    [Required, RegularExpression("^(Low|Normal|High)$")] public string Priority { get; init; } = "Normal";
    public DateOnly? StartsOn { get; init; }
    public required DateOnly DueOn { get; init; }
}

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record TaskAssignmentInput([Range(1, int.MaxValue)] int Version,
    [property: JsonRequired] Guid AssigneeId, [property: JsonRequired] DateOnly DueOn);
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record TaskStatusInput([Range(1, int.MaxValue)] int Version,
    [Required, RegularExpression("^(InProgress|Completed)$")] string Status, [MaxLength(2000)] string? Note);
public sealed class TaskQuery
{
    public Guid? DepartmentId { get; init; }
    public Guid? AssigneeId { get; init; }
    public Guid? DecisionId { get; init; }
    [RegularExpression("^(Assigned|InProgress|Completed)$")] public string? Status { get; init; }
    public bool? Overdue { get; init; }
    [Range(1,1000000)] public int Page { get; init; } = 1;
    [Range(1,100)] public int PageSize { get; init; } = 25;
}

public sealed record TaskInfo(Guid Id, Guid DepartmentId, Guid? DecisionId, Guid AssigneeId, string Title, string? Description,
    string Priority, DateOnly StartsOn, DateOnly DueOn, string Status, bool IsOverdue, int Version);
public sealed record TaskHistoryInfo(int Version, Guid ActorId, Guid AssigneeId, DateOnly DueOn, string Status,
    DateTimeOffset At, string? Note);
public sealed record TaskDetails(TaskInfo Task, List<TaskHistoryInfo> History, string? AssigneeEmail);
public sealed record TaskAssignee(Guid Id, string Email);
