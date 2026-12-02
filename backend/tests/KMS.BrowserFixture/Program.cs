using KMS.Domain.Notifications;
using KMS.Domain.Documents;
using KMS.Domain.Research;
using KMS.Domain.Teachers;
using KMS.Domain.Organization;
using KMS.Domain.Tasks;
using KMS.Infrastructure.Identity;
using KMS.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

if (args is ["verify-reports", var folder])
{
    DownloadedReports.Verify(folder);
    return;
}
var runId = Guid.ParseExact(Environment.GetEnvironmentVariable("KMS_BROWSER_RUN")!, "N");
var connection = $@"Server=(localdb)\MSSQLLocalDB;Database=KmsBrowser_{runId:N};Integrated Security=true;TrustServerCertificate=true";
var services = new ServiceCollection();
services.AddLogging();
services.AddDbContext<KmsDbContext>(o => o.UseSqlServer(connection));
services.AddIdentityCore<ApplicationUser>().AddRoles<IdentityRole<Guid>>().AddEntityFrameworkStores<KmsDbContext>();
services.AddScoped<AccountAdministration>();
services.AddScoped<AdminBootstrap>();
await using var provider = services.BuildServiceProvider();
await using var scope = provider.CreateAsyncScope();
var db = scope.ServiceProvider.GetRequiredService<KmsDbContext>();
if (args.SequenceEqual(["cleanup"]))
{
    await db.Database.EnsureDeletedAsync();
    return;
}
await db.Database.MigrateAsync();
var password = Environment.GetEnvironmentVariable("KMS_BROWSER_PASSWORD")!;
await scope.ServiceProvider.GetRequiredService<AdminBootstrap>().CreateAsync("admin@example.invalid", password, default);
var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
var admin = (await users.FindByEmailAsync("admin@example.invalid"))!;
var university = new University { Name = "Sınaq universiteti" };
db.Add(university);
var faculty = new Faculty { Name = "Fakültə", UniversityId = university.Id };
db.Add(faculty);
var department = new Department { Name = "İnformatika kafedrası", FacultyId = faculty.Id };
db.Add(department);
await db.SaveChangesAsync();

async Task<Guid> Account(string alias, string role, Guid? departmentId = null)
{
    var email = alias + "@example.invalid";
    var created = await scope.ServiceProvider.GetRequiredService<AccountAdministration>()
        .SaveAsync(admin.Id, null, email, departmentId ?? department.Id, role, true, default);
    var user = await users.FindByEmailAsync(email);
    if (created.Result != AccountResult.Saved || user == null || !(await users.AddPasswordAsync(user, password)).Succeeded)
        throw new InvalidOperationException("Browser fixture account creation failed.");
    return user.Id;
}
var head = await Account("head", "DepartmentHead");
var teacher = await Account("teacher", "Teacher");
var recordsDepartment = new Department { Name = "Sənəd sınaq kafedrası", FacultyId = faculty.Id };
db.Add(recordsDepartment);
await db.SaveChangesAsync();
await Account("secretary", "DepartmentSecretary", recordsDepartment.Id);
var reviewer = await Account("reviewer", "DepartmentHead", recordsDepartment.Id);
var executor = await Account("executor", "Teacher", recordsDepartment.Id);
db.Add(new Teacher { DepartmentId = recordsDepartment.Id, ApplicationUserId = executor, Email = "executor@example.invalid",
    FirstName = "Nigar", LastName = "Hüseynova", EmploymentStatus = "Active" });
var today = DateOnly.FromDateTime(DateTime.UtcNow);
db.Add(new KMS.Domain.Academic.AcademicYear { UniversityId = university.Id, Name = "Cari tədris ili",
    StartsOn = today.AddMonths(-1), EndsOn = today.AddMonths(10) });
db.Add(new TaskItem { DepartmentId = recordsDepartment.Id, AssigneeId = reviewer, Title = "ForeignOnly",
    StartsOn = today, DueOn = today.AddDays(3), Priority = "Normal" });
var foreignProfile = new Teacher { DepartmentId = recordsDepartment.Id, Email = "research@example.invalid",
    FirstName = "Leyla", LastName = "Həsənova", EmploymentStatus = "Active" };
db.Add(foreignProfile);
db.Add(new ScientificActivity { TeacherId = foreignProfile.Id, Title = "Kitab üzrə araşdırma II", Category = "Book",
    ActivityDate = new DateOnly(2026,11,1), Organization = "KMS" });
db.Add(new ScientificActivity { TeacherId = foreignProfile.Id, Title = "ForeignOnly", Category = "Grant", ActivityDate = today });
var task = new TaskItem { DepartmentId = department.Id, AssigneeId = teacher, Title = "Seminar planını hazırlayın",
    StartsOn = today, DueOn = today.AddDays(7), Priority = "Normal" };
db.Add(task);
var profile = new Teacher { DepartmentId = department.Id, ApplicationUserId = teacher, Email = "teacher@example.invalid",
    FirstName = "Aysel", LastName = "Əliyeva", EmploymentStatus = "Active" };
db.Add(profile);
db.Add(new ScientificActivity { TeacherId = profile.Id, Title = "İnformatika tədqiqatı", Category = "Article", ActivityDate = today });
var document = new Document { DepartmentId = department.Id, AuthorId = head, Title = "Seminar protokolu",
    Category = "Protokol", Status = "Submitted", CreatedAt = DateTimeOffset.UtcNow };
document.Versions.Add(new DocumentVersion { Number = 1, UploadedBy = head, UploadedAt = document.CreatedAt,
    FileName = "seminar.pdf", ContentType = "application/pdf", Content = "%PDF-test"u8.ToArray() });
db.Add(document);
db.Add(new Notification { RecipientId = teacher, DepartmentId = department.Id, Kind = "DocumentSubmitted",
    ResourceId = document.Id, Version = 1, Message = "Seminar protokolu təqdim edildi", CreatedAt = DateTimeOffset.UtcNow });
await db.SaveChangesAsync();

