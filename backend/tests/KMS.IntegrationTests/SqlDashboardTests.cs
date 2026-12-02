using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using KMS.Api.Auth;
using System.Text.Json;
using KMS.Application.Dashboard;
using KMS.Domain.Documents;
using KMS.Domain.Research;
using KMS.Domain.Tasks;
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

public sealed class SqlDashboardTests
{
    [SqlServerFact]
    public async Task StatisticsRespectDepartmentScopeStatusesAndBakuDueDates()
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
        db.AddRange(u, f, a, b);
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


        using var secretary = await SignIn("secretary", a, "DepartmentSecretary");
        using var guest = factory.CreateClient(new() { BaseAddress = new Uri("https://localhost") });
        var url = $"/api/v1/departments/{a.Id}/dashboard";
        Assert.Equal(HttpStatusCode.Unauthorized, (await guest.GetAsync(url)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await teacher.GetAsync(url)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await secretary.GetAsync(url)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await outside.GetAsync(url)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await head.GetAsync($"/api/v1/departments/{Guid.NewGuid()}/dashboard")).StatusCode);
        var empty = (await head.GetFromJsonAsync<DashboardStatistics>(url))!;
        Assert.Equal(a.Id, empty.DepartmentId);
        Assert.Empty(empty.PendingDocuments);
        Assert.Equal(new ResearchStatistics(0, 0, 0, 0, 0), empty.ScientificActivities);

        var today = empty.AsOfDate;
        var yesterday = today.AddDays(-1);
        var foreignAccount = (await users.FindByEmailAsync("outside@example.invalid"))!.Id;
        Guid AddDocument(Department dep, Guid author, string status)
        {
            var doc = new Document { Id = Guid.NewGuid(), DepartmentId = dep.Id, AuthorId = author,
                Category = "Minutes", Title = status, Status = status, CreatedAt = DateTimeOffset.UtcNow };
            doc.Versions.Add(new DocumentVersion { Number = 1, UploadedBy = author, UploadedAt = doc.CreatedAt,
                FileName = "record.pdf", ContentType = "application/pdf", Content = "%PDF-test"u8.ToArray() });
            db.Add(doc);
            return doc.Id;
        }
        var pending = AddDocument(a, accountId, "Submitted");
        foreach (var status in new[] { "Draft", "Approved", "Archived", "ReturnedForRevision" })
            AddDocument(a, accountId, status);
        AddDocument(b, foreignAccount, "Submitted");

        var localTeacher = await db.Set<Teacher>().SingleAsync(t => t.ApplicationUserId == accountId);
        var otherTeacher = new Teacher { Id = Guid.NewGuid(), DepartmentId = b.Id, Email = "research@example.invalid",
            EmploymentStatus = "Active" };
        db.Add(otherTeacher);
        foreach (var category in new[] { "Article", "Article", "Conference", "Project", "Grant", "MethodicalGuide" })
            db.Add(new ScientificActivity { Id = Guid.NewGuid(), TeacherId = localTeacher.Id, Category = category,
                Title = category, ActivityDate = today });
        db.Add(new ScientificActivity { Id = Guid.NewGuid(), TeacherId = otherTeacher.Id, Category = "Grant",
            Title = "Foreign", ActivityDate = today });
        await db.SaveChangesAsync();

        var json = await head.GetFromJsonAsync<JsonElement>(url);
        var stats = json.Deserialize<DashboardStatistics>(JsonSerializerOptions.Web)!;
        Assert.False(json.TryGetProperty("tasks", out _));
        Assert.Equal(1, json.GetProperty("pendingDocumentCount").GetInt32());
        Assert.Equal(new PendingDocument(pending, "Submitted", 1), Assert.Single(stats.PendingDocuments));
        Assert.Equal(new ResearchStatistics(1, 1, 1, 1, 1), stats.ScientificActivities);
        Assert.Equal(5, json.GetProperty("scientificActivities").GetProperty("total").GetInt32());
        using var decision = await head.PostAsJsonAsync($"/api/v1/documents/{pending}/approve", new { expectedVersion = 1 });
        Assert.Equal(HttpStatusCode.NoContent, decision.StatusCode);
        Assert.Empty((await head.GetFromJsonAsync<DashboardStatistics>(url))!.PendingDocuments);
    }
}
