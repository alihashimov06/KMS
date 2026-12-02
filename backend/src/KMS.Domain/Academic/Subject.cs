namespace KMS.Domain.Academic;

public sealed class Subject
{
    public Guid Id { get; init; }
    public Guid DepartmentId { get; init; }
    public required string Code { get; set; }
    public required string Name { get; set; }
    public decimal Credits { get; set; }
    public string? Description { get; set; }
    public bool IsActive { get; set; }
}
