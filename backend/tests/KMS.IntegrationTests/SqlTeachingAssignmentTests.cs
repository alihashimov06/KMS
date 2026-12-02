using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using KMS.Api.Auth;
using KMS.Application.Academic;
using KMS.Domain.Academic;
using KMS.Domain.Organization;
using KMS.Domain.Teachers;
using KMS.Infrastructure.Identity;
using KMS.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace KMS.IntegrationTests;

public sealed class SqlTeachingAssignmentTests
{
    [SqlServerFact]
    public async Task AssignmentWritesRespectDepartmentSemesterAndYearClosure()
    {
        var connection = new SqlConnectionStringBuilder(Environment.GetEnvironmentVariable("KMS_TEST_SQL"))
        {
            InitialCatalog = $"KmsTest_{Guid.NewGuid():N}"
        };
        using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Development");
            builder.UseSetting("ConnectionStrings:Kms", connection.ConnectionString);
            builder.UseSetting("Jwt:SigningKey", Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)));
        });
        using var client = factory.CreateClient(new() { BaseAddress = new Uri("https://localhost"), HandleCookies = false });
        using var scope = factory.Services.CreateScope();
        var services = scope.ServiceProvider;
        var db = services.GetRequiredService<KmsDbContext>();
        await db.Database.MigrateAsync();
        var password = Convert.ToHexString(RandomNumberGenerator.GetBytes(32)) + "a1!";
        const string admin = "admin@example.invalid";
        await services.GetRequiredService<AdminBootstrap>().CreateAsync(admin, password, default);
        var university = new University { Id = Guid.NewGuid(), Name = "U" };
        var foreignUniversity = new University { Id = Guid.NewGuid(), Name = "V" };
        var faculty = new Faculty { Id = Guid.NewGuid(), UniversityId = university.Id, Name = "F" };
        var a = new Department { Id = Guid.NewGuid(), FacultyId = faculty.Id, Name = "A" };
        var b = new Department { Id = Guid.NewGuid(), FacultyId = faculty.Id, Name = "B" };
        db.AddRange(university, foreignUniversity, faculty, a, b);
        var start = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(5);
        (AcademicYear Year, Semester Term) Period(Guid universityId, DateOnly from)
        {
            var year = new AcademicYear { Id = Guid.NewGuid(), UniversityId = universityId, Name = from.ToString("yyyy-MM-dd"), StartsOn = from, EndsOn = from.AddMonths(12) };
            var term = new Semester { Id = Guid.NewGuid(), AcademicYearId = year.Id, Name = "Autumn", StartsOn = from, EndsOn = from.AddMonths(4) };
            db.AddRange(year, term);
            return (year, term);
        }
        var (year, semester) = Period(university.Id, start);
        var (_, oldTerm) = Period(university.Id, start.AddYears(-3));
        var (_, foreignTerm) = Period(foreignUniversity.Id, start);
        Subject SubjectFor(Department dept) => new() { Id = Guid.NewGuid(), DepartmentId = dept.Id, Code = "CS", Name = "Programming", Credits = 4, IsActive = true };
        var sa = SubjectFor(a);
        var sb = SubjectFor(b);
        db.AddRange(sa, sb);
        await db.SaveChangesAsync();

        var users = services.GetRequiredService<UserManager<ApplicationUser>>();
        var adminId = (await users.FindByEmailAsync(admin))!.Id;
        async Task<Guid> Account(string alias, Department dept, string role)
        {
            var email = alias + "@example.invalid";
            var result = await services.GetRequiredService<AccountAdministration>().SaveAsync(adminId, null, email, dept.Id, role, true, default);
            Assert.Equal(AccountResult.Saved, result.Result);
            Assert.True((await users.AddPasswordAsync((await users.FindByEmailAsync(email))!, password)).Succeeded);
            return result.Id!.Value;
        }
        await Account("head", a, "DepartmentHead");
        await Account("secretary", b, "DepartmentSecretary");
        var teacherUser = await Account("teacher", a, "Teacher");
        Teacher Instructor(Department d, string email, Guid? account = null) => new()
        {
            Id = Guid.NewGuid(), DepartmentId = d.Id, ApplicationUserId = account, EmploymentStatus = "Active", Email = email
        };
        var ta = Instructor(a, "teacher@example.invalid", teacherUser);
        var colleague = Instructor(a, "other@example.invalid");
        var tb = Instructor(b, "b@example.invalid");
        db.AddRange(ta, colleague, tb);
        await db.SaveChangesAsync();
        async Task Login(string alias)
        {
            using var response = await client.PostAsJsonAsync("/api/v1/auth/login", new { email = alias + "@example.invalid", password });
            response.EnsureSuccessStatusCode();
            var token = await response.Content.ReadFromJsonAsync<TokenResponse>();
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token!.AccessToken);
        }
        async Task<Guid> Create(string path, object input)
        {
            using var result = await client.PostAsJsonAsync(path, input);
            Assert.Equal(HttpStatusCode.Created, result.StatusCode);
            return (await result.Content.ReadFromJsonAsync<Dictionary<string, Guid>>())!["id"];
        }
        static string Path(Guid semesterId) => $"/api/v1/semesters/{semesterId}/teaching-assignments";
        const string groups = "/api/v1/student-groups";
        var path = Path(semester.Id);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync(path)).StatusCode);
        await Login("head");
        var ga = await Create(groups, new { departmentId = a.Id, code = "101" });
        var local = new AssignmentInput { SubjectId = sa.Id, TeacherId = ta.Id, GroupId = ga };
        var own = await Create(path, local);
        Assert.Equal(HttpStatusCode.Conflict, (await client.PostAsJsonAsync(path, local)).StatusCode);
        await Login("secretary");
        var gb = await Create(groups, new { departmentId = b.Id, code = "101" });
        var remote = new AssignmentInput { SubjectId = sb.Id, TeacherId = tb.Id, GroupId = gb };
        var other = await Create(path, remote);
        Assert.Equal(HttpStatusCode.NotFound, (await client.PutAsJsonAsync($"{path}/{own}", remote)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.DeleteAsync($"{path}/{own}")).StatusCode);
        await Login("head");
        foreach (var mixed in new[] {
            new AssignmentInput { SubjectId = sb.Id, TeacherId = ta.Id, GroupId = ga },
            new AssignmentInput { SubjectId = sa.Id, TeacherId = tb.Id, GroupId = ga },
            new AssignmentInput { SubjectId = sa.Id, TeacherId = ta.Id, GroupId = gb } })
            Assert.Equal(HttpStatusCode.NotFound, (await client.PostAsJsonAsync(path, mixed)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"{groups}/{gb}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"{path}/{other}")).StatusCode);
        Assert.Equal(0, (await client.GetFromJsonAsync<CalendarPage<AssignmentInfo>>($"{path}?groupId={gb}"))!.Total);
        var revised = new AssignmentInput { SubjectId = sa.Id, TeacherId = colleague.Id, GroupId = ga };
        Assert.Equal(HttpStatusCode.NoContent, (await client.PutAsJsonAsync($"{path}/{own}", revised)).StatusCode);
        Assert.Equal(colleague.Id, (await client.GetFromJsonAsync<AssignmentInfo>($"{path}/{own}"))!.TeacherId);
        var extra = await Create(path, local);
        await Login("teacher");
        Assert.Equal(extra, Assert.Single((await client.GetFromJsonAsync<CalendarPage<AssignmentInfo>>(path))!.Items).Id);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"{path}/{own}")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.DeleteAsync($"{path}/{extra}")).StatusCode);
        await Login("admin");
        Assert.Equal(3, (await client.GetFromJsonAsync<CalendarPage<AssignmentInfo>>(path))!.Total);
        Assert.Equal(HttpStatusCode.NotFound, (await client.PostAsJsonAsync(Path(foreignTerm.Id), local)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await client.PostAsJsonAsync(Path(oldTerm.Id), local)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await client.DeleteAsync($"{path}/{extra}")).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await client.PostAsync($"/api/v1/academic-years/{year.Id}/close", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await client.PostAsJsonAsync(path, local)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await client.PutAsJsonAsync($"{path}/{own}", local)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await client.DeleteAsync($"{path}/{own}")).StatusCode);
        var saved = await client.GetFromJsonAsync<AssignmentInfo>($"{path}/{own}");
        Assert.Equal(new AssignmentInfo(own, semester.Id, sa.Id, colleague.Id, ga), saved);
    }
}
