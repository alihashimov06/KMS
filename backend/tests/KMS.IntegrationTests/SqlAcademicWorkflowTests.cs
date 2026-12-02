using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using KMS.Api.Auth;
using KMS.Application.Academic;
using KMS.Infrastructure.Identity;
using KMS.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace KMS.IntegrationTests;

public sealed class SqlAcademicWorkflowTests
{
    [SqlServerFact]
    public async Task AcademicRecordsCreatedThroughApiRemainLinkedAfterYearClosure()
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
        const string email = "academic-admin@example.invalid";
        var password = Convert.ToHexString(RandomNumberGenerator.GetBytes(32)) + "a1!";
        using (var scope = factory.Services.CreateScope())
        {
            await scope.ServiceProvider.GetRequiredService<KmsDbContext>().Database.MigrateAsync();
            await scope.ServiceProvider.GetRequiredService<AdminBootstrap>().CreateAsync(email, password, default);
        }

        using var client = factory.CreateClient(new() { BaseAddress = new Uri("https://localhost/api/v1/") });
        using var login = await client.PostAsJsonAsync("auth/login", new { email, password });
        login.EnsureSuccessStatusCode();
        var token = await login.Content.ReadFromJsonAsync<TokenResponse>();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token!.AccessToken);

        async Task<Guid> Create(string path, object body)
        {
            using var response = await client.PostAsJsonAsync(path, body);
            Assert.Equal(HttpStatusCode.Created, response.StatusCode);
            return (await response.Content.ReadFromJsonAsync<Dictionary<string, Guid>>())!["id"];
        }

        var universityId = await Create("universities", new { name = "University" });
        var facultyId = await Create("faculties", new { name = "Engineering", universityId });
        var departmentId = await Create("departments", new { name = "Computing", facultyId });
        var teacherId = await Create("teachers", new { departmentId, firstName = "Leyla", lastName = "Aliyeva",
            email = "teacher@example.invalid", position = "Lecturer", employmentStatus = "Active" });
        var subjectId = await Create("subjects", new { departmentId, code = "CS101", name = "Programming", credits = 4.5m, isActive = true });
        var groupId = await Create("student-groups", new { departmentId, code = "A1" });
        var startsOn = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(7);
        var yearId = await Create("academic-years", new { universityId, name = "Test year", startsOn, endsOn = startsOn.AddYears(1) });
        var semesterId = await Create($"academic-years/{yearId}/semesters", new { name = "Autumn", startsOn, endsOn = startsOn.AddMonths(4) });
        var path = $"semesters/{semesterId}/teaching-assignments";
        var input = new { subjectId, teacherId, groupId };
        var id = await Create(path, input);
        var expected = new AssignmentInfo(id, semesterId, subjectId, teacherId, groupId);
        var page = await client.GetFromJsonAsync<CalendarPage<AssignmentInfo>>($"{path}?subjectId={subjectId}&teacherId={teacherId}&groupId={groupId}");
        Assert.Equal(expected, Assert.Single(page!.Items));

        using var closed = await client.PostAsync($"academic-years/{yearId}/close", null);
        Assert.Equal(HttpStatusCode.NoContent, closed.StatusCode);
        Assert.True((await client.GetFromJsonAsync<AcademicYearInfo>($"academic-years/{yearId}"))!.IsReadOnly);
        Assert.Equal(HttpStatusCode.Conflict, (await client.DeleteAsync($"{path}/{id}")).StatusCode);
        Assert.Equal(expected, await client.GetFromJsonAsync<AssignmentInfo>($"{path}/{id}"));
    }
}
