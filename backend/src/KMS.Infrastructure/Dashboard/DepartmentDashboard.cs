using System.Data;
using KMS.Application.Dashboard;
using KMS.Domain.Documents;
using KMS.Domain.Research;
using KMS.Domain.Tasks;
using KMS.Domain.Teachers;
using KMS.Infrastructure.Academic;
using KMS.Infrastructure.Organization;
using KMS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace KMS.Infrastructure.Dashboard;

public sealed class DepartmentDashboard(KmsDbContext db, OrganizationDirectory directory, AcademicCalendar calendar)
{
    public async Task<DashboardStatistics?> Read(Guid actor, Guid departmentId, CancellationToken ct)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        if (!await directory.Departments(actor, false).AnyAsync(d => d.Id == departmentId, ct)) return null;

        var today = calendar.Today;
        var documents = await db.Set<Document>().Where(d => d.DepartmentId == departmentId && d.Status == "Submitted")
            .OrderBy(d => d.Title).ThenBy(d => d.Id)
            .Select(d => new PendingDocument(d.Id, d.Title, d.CurrentVersion)).ToListAsync(ct);
        var catalog = await KMS.Infrastructure.Research.ScientificActivities.DepartmentCatalog(db, departmentId, ct);
        var categories = catalog.GroupBy(a => a.Category).ToDictionary(g => g.Key, g => g.Count());
        await transaction.CommitAsync(ct);
        return new(departmentId, today, documents, new(
            categories.GetValueOrDefault("Article"), categories.GetValueOrDefault("Conference"),
            categories.GetValueOrDefault("Project"), categories.GetValueOrDefault("Grant"),
            categories.GetValueOrDefault("MethodicalGuide"), categories.GetValueOrDefault("MethodicalInstruction"),
            categories.GetValueOrDefault("TeachingAid"), categories.GetValueOrDefault("Book")));
    }
}
