namespace KMS.Domain.Research;

public sealed class ScientificActivity
{
    public Guid Id { get; init; }
    public Guid TeacherId { get; init; }
    public string Category { get; set; } = "";
    public string Title { get; set; } = "";
    public DateOnly ActivityDate { get; set; }
    public string? Organization { get; set; }
    public string? Reference { get; set; }
    public string? Description { get; set; }
    public List<string> ExternalCoauthors { get; set; } = [];
    public List<Guid> CoauthorIds { get; set; } = [];
    public int Version { get; set; } = 1;
}
