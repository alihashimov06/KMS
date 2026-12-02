namespace KMS.Application.Dashboard;

public sealed record PendingDocument(Guid Id, string Title, int Version);
public sealed record ResearchStatistics(int Article, int Conference, int Project, int Grant, int MethodicalGuide, int MethodicalInstruction = 0, int TeachingAid = 0, int Book = 0)
{
    public int Total => Article + Conference + Project + Grant + MethodicalGuide + MethodicalInstruction + TeachingAid + Book;
}

public sealed record DashboardStatistics(Guid DepartmentId, DateOnly AsOfDate,
    List<PendingDocument> PendingDocuments, ResearchStatistics ScientificActivities)
{
    public int PendingDocumentCount => PendingDocuments.Count;
}
