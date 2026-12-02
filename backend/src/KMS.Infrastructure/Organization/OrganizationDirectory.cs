using KMS.Application.Organization;
using KMS.Domain.Organization;
using KMS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace KMS.Infrastructure.Organization;

public sealed class OrganizationDirectory(KmsDbContext db)
{
    public IQueryable<OrganizationItem> Universities(Guid actorId, bool admin)
    {
        var universities = db.Set<University>().AsNoTracking();
        if (!admin)
        {
            var facultyIds = AssignedDepartments(actorId).Select(d => d.FacultyId);
            var universityIds = db.Set<Faculty>().Where(f => facultyIds.Contains(f.Id)).Select(f => f.UniversityId);
            universities = universities.Where(u => universityIds.Contains(u.Id));
        }
        return universities.Select(u => new OrganizationItem { Id = u.Id, Name = u.Name });
    }

    public IQueryable<OrganizationItem> Faculties(Guid actorId, bool admin, Guid? universityId = null)
    {
        var faculties = db.Set<Faculty>().AsNoTracking();
        if (!admin)
        {
            var ids = AssignedDepartments(actorId).Select(d => d.FacultyId);
            faculties = faculties.Where(f => ids.Contains(f.Id));
        }
        if (universityId.HasValue) faculties = faculties.Where(f => f.UniversityId == universityId);
        return faculties.Select(f => new OrganizationItem { Id = f.Id, Name = f.Name, ParentId = f.UniversityId });
    }

    public IQueryable<OrganizationItem> Departments(Guid actorId, bool admin, Guid? facultyId = null)
    {
        var departments = admin ? db.Set<Department>().AsNoTracking() : AssignedDepartments(actorId);
        if (facultyId.HasValue) departments = departments.Where(d => d.FacultyId == facultyId);
        return departments.Select(d => new OrganizationItem { Id = d.Id, Name = d.Name, ParentId = d.FacultyId });
    }

    private IQueryable<Department> AssignedDepartments(Guid actorId) =>
        db.Set<Department>().AsNoTracking().Where(d => db.Users.Any(u => u.Id == actorId && u.DepartmentId == d.Id));

    public static Task<OrganizationItem?> FindAsync(IQueryable<OrganizationItem> rows, Guid id, CancellationToken ct) =>
        rows.SingleOrDefaultAsync(r => r.Id == id, ct);

    public static async Task<OrganizationPage> PageAsync(IQueryable<OrganizationItem> rows, string? search,
        bool descending, int page, int size, CancellationToken ct)
    {
        if (!string.IsNullOrWhiteSpace(search)) rows = rows.Where(r => r.Name.Contains(search.Trim()));
        var total = await rows.CountAsync(ct);
        var ordered = descending ? rows.OrderByDescending(r => r.Name) : rows.OrderBy(r => r.Name);
        var items = await ordered.ThenBy(r => r.Id).Skip((page - 1) * size).Take(size).ToListAsync(ct);
        return new OrganizationPage(items, page, size, total);
    }
}
