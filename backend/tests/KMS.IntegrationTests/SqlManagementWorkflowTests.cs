using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using KMS.Api.Auth;
using KMS.Application.Meetings;
using KMS.Application.Research;
using KMS.Application.Tasks;
using KMS.Application.WorkPlans;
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

public sealed class SqlManagementWorkflowTests
{
    [SqlServerFact]
    public async Task TeacherCompletesResearchPlannedAndAssignedByTheDepartment()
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
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<KmsDbContext>();
        await db.Database.MigrateAsync();
        var password = Convert.ToHexString(RandomNumberGenerator.GetBytes(32)) + "a1!";
        const string admin = "admin@example.invalid";
        await scope.ServiceProvider.GetRequiredService<AdminBootstrap>().CreateAsync(admin, password, default);
        var u = new University { Id = Guid.NewGuid(), Name = "University" };
        var f = new Faculty { Id = Guid.NewGuid(), Name = "Faculty", UniversityId = u.Id };
        var a = new Department { Id = Guid.NewGuid(), Name = "A", FacultyId = f.Id };
        var b = new Department { Id = Guid.NewGuid(), Name = "B", FacultyId = f.Id };
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var year = new AcademicYear { Id = Guid.NewGuid(), UniversityId = u.Id, Name = "Open",
            StartsOn = today.AddDays(-10), EndsOn = today.AddMonths(6) };
        db.AddRange(u, f, a, b, year);
        await db.SaveChangesAsync();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var adminId = (await users.FindByEmailAsync(admin))!.Id;
        async Task<HttpClient> SignIn(string alias, Department department, string role)
        {
            var email = alias + "@example.invalid";
            var account = await scope.ServiceProvider.GetRequiredService<AccountAdministration>()
                .SaveAsync(adminId, null, email, department.Id, role, true, default);
            Assert.Equal(AccountResult.Saved, account.Result);
            var user = (await users.FindByEmailAsync(email))!;
            Assert.True((await users.AddPasswordAsync(user, password)).Succeeded);
            if (role == "Teacher")
            {
                db.Add(new Teacher { Id = Guid.NewGuid(), DepartmentId = department.Id, ApplicationUserId = user.Id,
                    Email = email, EmploymentStatus = "Active" });
                await db.SaveChangesAsync();
            }
            var client = factory.CreateClient(new() { BaseAddress = new Uri("https://localhost"), HandleCookies = false });
            using var response = await client.PostAsJsonAsync("/api/v1/auth/login", new { email, password });
            response.EnsureSuccessStatusCode();
            var token = await response.Content.ReadFromJsonAsync<TokenResponse>();
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token!.AccessToken);
            return client;
        }

        using var teacher = await SignIn("owner", a, "Teacher");
        using var head = await SignIn("head", a, "DepartmentHead");
        using var outside = await SignIn("outside", b, "DepartmentHead");
        var accountId = (await users.FindByEmailAsync("owner@example.invalid"))!.Id;

        static async Task<Guid> Create(HttpClient client, string url, object input)
        {
            using var result = await client.PostAsJsonAsync(url, input);
            Assert.Equal(HttpStatusCode.Created, result.StatusCode);
            return (await result.Content.ReadFromJsonAsync<Dictionary<string, Guid>>())!["id"];
        }

        const string title = "Department research article";
        const string plans = "/api/v1/work-plans";
        var planUrl = $"{plans}/{await Create(teacher, plans, new { academicYearId = year.Id })}";
        var activities = new[] { new { category = "Scientific", description = title, plannedResult = "Submit manuscript" } };
        Assert.Equal(HttpStatusCode.NoContent, (await teacher.PutAsJsonAsync(planUrl, new { version = 1, activities })).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await teacher.PostAsJsonAsync(planUrl + "/submit", new { version = 2 })).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await head.PostAsJsonAsync(planUrl + "/approve", new { version = 3 })).StatusCode);
        var plan = (await head.GetFromJsonAsync<PlanDetails>(planUrl))!;
        Assert.Equal("Approved", plan.Plan.Status);

        const string meetings = "/api/v1/meetings";
        var meetingId = await Create(head, meetings, new { departmentId = a.Id, title, startsAt = DateTimeOffset.UtcNow });
        var meetingUrl = $"{meetings}/{meetingId}";
        var participants = new[] { new ParticipantInput(accountId, "Present") };
        Assert.Equal(HttpStatusCode.NoContent, (await head.PutAsJsonAsync(meetingUrl + "/participants", new { version = 1, participants })).StatusCode);
        var decisionId = await Create(head, meetingUrl + "/decisions", new { version = 2, text = Assert.Single(plan.Activities).PlannedResult });
        var meeting = (await teacher.GetFromJsonAsync<MeetingDetails>(meetingUrl))!;
        Assert.Equal(decisionId, Assert.Single(meeting.Decisions).Id);

        const string research = "/api/v1/scientific-activities";
        var articleId = await Create(teacher, research, new { category = "Article", title, activityDate = today });
        var articleUrl = $"{research}/{articleId}";
        var article = (await head.GetFromJsonAsync<ActivityInfo>(articleUrl))!;
        Assert.Equal(plan.Plan.TeacherId, article.TeacherId);
        foreach (var url in new[] { planUrl, meetingUrl, articleUrl })
            Assert.Equal(HttpStatusCode.NotFound, (await outside.GetAsync(url)).StatusCode);
    }
}
