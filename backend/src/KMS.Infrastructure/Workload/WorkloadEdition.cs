namespace KMS.Infrastructure.Workload;

// A revision is immutable; restoration creates a new revision in the same scope.
public sealed class WorkloadEdition
{
    public Guid DepartmentId { get; set; }
    public Guid YearId { get; set; }
    public required string Term { get; set; }
    public required string Level { get; set; }
    public int Version { get; set; }
    public required string Actor { get; set; }
    public required string Operation { get; set; }
    public DateTimeOffset At { get; set; }
    public required string Payload { get; set; }
    public decimal Hours { get; set; }
}
public sealed class WorkloadFile
{
    public Guid Id { get; set; }
    public Guid DepartmentId { get; set; }
    public required string Name { get; set; }
    public required byte[] Content { get; set; }
}
