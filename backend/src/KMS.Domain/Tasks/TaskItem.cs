namespace KMS.Domain.Tasks;

public enum ExecutionStatus { Assigned, InProgress, Completed }

public sealed class TaskItem
{
    public Guid Id { get; init; }
    public Guid DepartmentId { get; init; }
    public Guid? DecisionId { get; init; }
    public Guid AssigneeId { get; set; }
    public required string Title { get; init; }
    public string? Description { get; init; }
    public required string Priority { get; init; }
    public DateOnly StartsOn { get; init; }
    public DateOnly DueOn { get; set; }
    public ExecutionStatus Status { get; private set; } = ExecutionStatus.Assigned;
    public int Version { get; set; } = 1;
    public List<TaskEvent> History { get; } = [];

    public bool Advance(ExecutionStatus next)
    {
        if (!((Status == ExecutionStatus.Assigned && next == ExecutionStatus.InProgress) ||
              (Status == ExecutionStatus.InProgress && next == ExecutionStatus.Completed))) return false;
        Status = next;
        return true;
    }
}

public sealed class TaskEvent
{
    public long Id { get; init; }
    public int Version { get; init; }
    public Guid ActorId { get; init; }
    public Guid AssigneeId { get; init; }
    public DateOnly DueOn { get; init; }
    public ExecutionStatus Status { get; init; }
    public DateTimeOffset At { get; init; }
    public string? Note { get; init; }
}
