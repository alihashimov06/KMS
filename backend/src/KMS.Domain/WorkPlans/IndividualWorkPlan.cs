namespace KMS.Domain.WorkPlans;

public enum PlanStatus { Draft, Submitted, ReturnedForRevision, Approved }

public sealed class IndividualWorkPlan
{
    public Guid Id { get; init; }
    public Guid TeacherId { get; init; }
    public Guid AcademicYearId { get; init; }
    public PlanStatus Status { get; private set; } = PlanStatus.Draft;
    public int Version { get; private set; } = 1;
    public List<WorkPlanActivity> Activities { get; } = [];
    public List<PlanEvent> History { get; } = [];
    public bool CanEdit => Status is PlanStatus.Draft or PlanStatus.ReturnedForRevision;

    public void RecordEdit() => Version++;

    public bool TryTransition(PlanStatus next)
    {
        var allowed = next switch
        {
            PlanStatus.Draft => Status is PlanStatus.Submitted or PlanStatus.Approved,
            PlanStatus.Submitted => CanEdit && Activities.Count > 0,
            PlanStatus.ReturnedForRevision or PlanStatus.Approved => Status == PlanStatus.Submitted,
            _ => false
        };
        if (!allowed) return false;
        Status = next;
        Version++;
        return true;
    }
}

public sealed class WorkPlanActivity
{
    public long Id { get; init; }
    public int Position { get; init; }
    public required string Category { get; init; }
    public required string Description { get; init; }
    public required string PlannedResult { get; init; }
    public string? ActualResult { get; init; }
}

public sealed class PlanEvent
{
    public long Id { get; init; }
    public int Version { get; init; }
    public PlanStatus Status { get; init; }
    public Guid ActorId { get; init; }
    public DateTimeOffset At { get; init; }
    public string? Comment { get; init; }
}
