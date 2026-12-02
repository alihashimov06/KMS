using KMS.Domain.Research;
using KMS.Domain.Tasks;
using KMS.Domain.Teachers;
using KMS.Infrastructure.Organization;
using KMS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace KMS.Infrastructure.Reports;

public sealed record DepartmentReport(string Title, string Department, string[] Headers, List<object[]> Rows);

public sealed class DepartmentReports(KmsDbContext db, OrganizationDirectory directory)
{
    public async Task<DepartmentReport?> Read(Guid actor, Guid departmentId, CancellationToken ct)
    {
        var departments = directory.Departments(actor, false).Where(d => d.Id == departmentId);
        var name = await departments.Select(d => d.Name).SingleOrDefaultAsync(ct);
        if (name == null) return null;
        var activities = await KMS.Infrastructure.Research.ScientificActivities.DepartmentCatalog(db, departmentId, ct);
        return Build(name, activities);
    }

    public static DepartmentReport Build(string name, List<KMS.Application.Research.ActivityInfo> activities, bool includeDescription = false)
    {
        string[] headers = ["Fəaliyyət", "Müəlliflər", "Kateqoriya", "Çıxış tarixi", "Nəşriyyat"];
        var rows = activities.Select(a =>
        {
            object[] row = [a.Title, string.Join(", ", a.Authors.Select(n => n.Name).Concat(a.ExternalCoauthors)), a.Category, a.ActivityDate, a.Publisher ?? ""];
            return includeDescription ? [.. row, a.Description ?? ""] : row;
        }).ToList();
        return new("Elmi fəaliyyət", name, includeDescription ? [.. headers, "Təsvir"] : headers, rows);
    }
}
