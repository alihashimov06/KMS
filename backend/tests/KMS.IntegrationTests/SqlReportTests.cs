using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using KMS.Api.Auth;
using KMS.Application.Academic;
using KMS.Application.Dashboard;
using KMS.Application.Documents;
using KMS.Application.Notifications;
using ClosedXML.Excel;
using UglyToad.PdfPig;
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

public sealed class SqlReportTests
{
    [SqlServerFact]
    public async Task Phase5ReportsMatchDashboardAndFollowDocumentAndNotificationWorkflow()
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

        static async Task<Guid> Create(HttpClient client, string url, object input)
        {
            using var result = await client.PostAsJsonAsync(url, input);
            Assert.Equal(HttpStatusCode.Created, result.StatusCode);
            return (await result.Content.ReadFromJsonAsync<Dictionary<string, Guid>>())!["id"];
        }

        using var foreignTeacher = await SignIn("foreignteacher", b, "Teacher");
        using var secretary = await SignIn("secretary", a, "DepartmentSecretary");
        using var guest = factory.CreateClient(new() { BaseAddress = new Uri("https://localhost") });
        var foreignId = (await users.FindByEmailAsync("foreignteacher@example.invalid"))!.Id;
        var root = $"/api/v1/departments/{a.Id}/reports";
        const string activityName = "Əlaqə";
        var due = today.AddDays(10);
        await Create(foreignTeacher, "/api/v1/scientific-activities", new { category = "Grant", title = "ForeignOnly", activityDate = today });
        await Create(teacher, "/api/v1/scientific-activities", new { category = "Article", title = activityName,
            activityDate = today, organization = "KMS", reference = "REF-42" });
        await Create(teacher, "/api/v1/scientific-activities", new { category = "Grant", title = "Qrant", activityDate = today.AddDays(-2) });
        Assert.Equal(HttpStatusCode.BadRequest, (await head.GetAsync(root + "/scientific-activities?format=csv")).StatusCode);

        foreach (var kind in new[] { "scientific-activities" })
        {
            var expected = new[] { activityName, "owner@example.invalid", "Article", today.ToString("yyyy-MM-dd"), "KMS" };
            foreach (var format in new[] { "xlsx", "pdf" })
            {
                var path = $"{root}/{kind}?format={format}";
                Assert.Equal(HttpStatusCode.NotFound, (await outside.GetAsync(path)).StatusCode);
                Assert.Equal(HttpStatusCode.Unauthorized, (await guest.GetAsync(path)).StatusCode);
                Assert.Equal(HttpStatusCode.Forbidden, (await teacher.GetAsync(path)).StatusCode);
                Assert.Equal(HttpStatusCode.Forbidden, (await secretary.GetAsync(path)).StatusCode);
                using var response = await head.GetAsync(path);
                response.EnsureSuccessStatusCode();
                Assert.EndsWith("." + format, response.Content.Headers.ContentDisposition!.FileNameStar);
                var bytes = await response.Content.ReadAsByteArrayAsync();
                if (format == "pdf")
                {
                    Assert.Equal("application/pdf", response.Content.Headers.ContentType!.MediaType);
                    using var pdf = PdfDocument.Open(bytes);
                    var content = string.Concat(pdf.GetPages().Select(p => p.Text));
                    foreach (var value in expected) Assert.Contains(value, content);
                    Assert.DoesNotContain("ForeignOnly", content);
                    Assert.Contains("Qrant", content);
                }
                else
                {
                    Assert.Equal("application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", response.Content.Headers.ContentType!.MediaType);
                    using var book = new XLWorkbook(new MemoryStream(bytes));
                    var sheet = book.Worksheet(1);
                    Assert.Equal(2, sheet.Cell(1, 3).GetValue<int>());
                    Assert.Equal(4, sheet.LastRowUsed()!.RowNumber());
                    Assert.False(sheet.Cell(3, 1).HasFormula);
                    for (var i = 0; i < expected.Length; i++)
                    {
                        var cell = sheet.Cell(3, i + 1);
                        var value = cell.DataType == XLDataType.DateTime ? cell.GetDateTime().ToString("yyyy-MM-dd") : cell.GetString();
                        Assert.Equal(expected[i], value);
                    }
                    Assert.Equal("Qrant", sheet.Cell(4, 1).GetString());
                }
            }
        }

        var department = $"/api/v1/departments/{a.Id}";
        var dashboard = (await head.GetFromJsonAsync<DashboardStatistics>(department + "/dashboard"))!;
        Assert.Equal(new ResearchStatistics(1, 0, 0, 1, 0), dashboard.ScientificActivities);
        const string inbox = "/api/v1/notifications";
        Assert.Empty((await teacher.GetFromJsonAsync<CalendarPage<NotificationInfo>>(inbox))!.Items);
        using var researchWorkbook = new XLWorkbook(new MemoryStream(await head.GetByteArrayAsync(root + "/scientific-activities?format=xlsx")));
        Assert.Equal(dashboard.ScientificActivities.Total, researchWorkbook.Worksheet(1).Cell(1, 3).GetValue<int>());

        var report = await head.GetByteArrayAsync(root + "/scientific-activities?format=pdf");
        using var completedReport = PdfDocument.Open(report);
        Assert.Contains(activityName, string.Concat(completedReport.GetPages().Select(p => p.Text)));
        await VerifyReportArchive(report, head, secretary, outside, department);
    }

    private static async Task VerifyReportArchive(byte[] report, HttpClient head, HttpClient secretary, HttpClient outside, string department)
    {
        const string documents = "/api/v1/documents";
        const string inbox = "/api/v1/notifications";
        const string title = "Tapşırıqların icra hesabatı";
        using var form = new MultipartFormDataContent();
        form.Add(new StringContent(title), "title");
        form.Add(new StringContent("Hesabat"), "category");
        var file = new ByteArrayContent(report);
        file.Headers.ContentType = new MediaTypeHeaderValue("application/pdf");
        form.Add(file, "file", "tasks.pdf");
        using var created = await secretary.PostAsync(documents, form);
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var url = created.Headers.Location!.ToString();
        var draft = (await secretary.GetFromJsonAsync<DocumentDetails>(url))!.Document;
        var version = new { expectedVersion = draft.CurrentVersion };
        Assert.Equal(HttpStatusCode.NoContent, (await secretary.PostAsJsonAsync(url + "/submit", version)).StatusCode);
        var dashboard = (await head.GetFromJsonAsync<DashboardStatistics>(department + "/dashboard"))!;
        Assert.Equal(new PendingDocument(draft.Id, title, 1), Assert.Single(dashboard.PendingDocuments));
        var submitted = Assert.Single((await head.GetFromJsonAsync<CalendarPage<NotificationInfo>>(inbox))!.Items);
        Assert.Equal(("DocumentSubmitted", draft.Id, 1), (submitted.Kind, submitted.ResourceId, submitted.Version));
        Assert.Equal(HttpStatusCode.NotFound, (await outside.PostAsJsonAsync(url + "/approve", version)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await head.PostAsJsonAsync(url + "/approve", version)).StatusCode);
        Assert.Empty((await head.GetFromJsonAsync<DashboardStatistics>(department + "/dashboard"))!.PendingDocuments);
        Assert.Equal(HttpStatusCode.NoContent, (await head.PostAsJsonAsync(url + "/archive", version)).StatusCode);
        var archived = Assert.Single((await secretary.GetFromJsonAsync<CalendarPage<DocumentSummary>>(documents + "/archive"))!.Items);
        Assert.Equal((draft.Id, "Archived", 1), (archived.Id, archived.Status, archived.CurrentVersion));
        Assert.Equal(report, await secretary.GetByteArrayAsync($"{url}/versions/1/file"));
        var decisions = (await secretary.GetFromJsonAsync<CalendarPage<NotificationInfo>>(inbox))!.Items;
        Assert.Equal(2, decisions.Count);
        Assert.All(decisions, n => Assert.Equal((draft.Id, 1), (n.ResourceId, n.Version)));
        Assert.Contains(decisions, n => n.Kind == "DocumentApproved");
        Assert.Contains(decisions, n => n.Kind == "DocumentArchived");
        Assert.Empty((await outside.GetFromJsonAsync<CalendarPage<DocumentSummary>>(documents + "/archive"))!.Items);
        Assert.Empty((await outside.GetFromJsonAsync<CalendarPage<NotificationInfo>>(inbox))!.Items);
    }
}
