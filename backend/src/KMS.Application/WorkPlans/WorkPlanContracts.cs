using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace KMS.Application.WorkPlans;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record ActivityInput([Required, RegularExpression("^(Teaching|Scientific|Methodical|Other)$")] string Category,
    [Required, MaxLength(2000)] string Description, [Required, MaxLength(2000)] string PlannedResult,
    [MaxLength(2000)] string? ActualResult);

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record CreatePlan(Guid AcademicYearId, Guid? TeacherId = null);
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record EditPlan([Range(1, int.MaxValue)] int Version, [Required] List<ActivityInput> Activities);
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record PlanDecision([Range(1, int.MaxValue)] int Version);
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record ReturnPlan([Range(1, int.MaxValue)] int Version, [Required, MaxLength(2000)] string Comment);

public sealed record PlanSummary(Guid Id, Guid TeacherId, Guid AcademicYearId, string Status, int Version);
public sealed record HistoryItem(int Version, string Status, Guid ActorId, DateTimeOffset At, string? Comment);
public sealed record PlanDetails(PlanSummary Plan, List<ActivityInput> Activities, List<HistoryItem> History);
