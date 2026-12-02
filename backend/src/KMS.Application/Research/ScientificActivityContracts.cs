using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace KMS.Application.Research;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public class ScientificActivityInput
{
    public const string Categories = "^(Article|Conference|Project|Grant|MethodicalGuide|MethodicalInstruction|TeachingAid|Book)$";
    [Required, RegularExpression(Categories)] public required string Category { get; init; }
    [Required, MaxLength(300)] public required string Title { get; init; }
    public required DateOnly ActivityDate { get; init; }
    [MaxLength(100)] public List<string>? ExternalCoauthors { get; init; }
    [MaxLength(100)] public List<Guid>? CoauthorIds { get; init; }
    [MaxLength(300)] public string? Publisher { get; init; }
    [MaxLength(300)] public string? Organization { get; init; }
    [MaxLength(500)] public string? Reference { get; init; }
    [MaxLength(4000)] public string? Description { get; init; }
}

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed class UpdateActivity : ScientificActivityInput
{
    [Range(1, int.MaxValue)] public required int Version { get; init; }
}

public sealed record ActivityInfo(Guid Id, Guid TeacherId, string Category, string Title, DateOnly ActivityDate,
    string? Organization, string? Reference, string? Description, int Version)
{
    public string? Publisher => Organization;
    public List<string> ExternalCoauthors { get; init; } = [];
    public List<AuthorName> Authors { get; init; } = [];
}
public sealed record AuthorName(Guid Id, string Name, bool IsSelf = false);
