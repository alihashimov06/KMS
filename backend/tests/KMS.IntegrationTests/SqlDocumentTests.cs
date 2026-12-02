using System.Net;
using KMS.Application.Notifications;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using KMS.Api.Auth;
using KMS.Application.Academic;
using KMS.Application.Documents;
using KMS.Domain.Organization;
using KMS.Infrastructure.Identity;
using KMS.Infrastructure.Organization;
using KMS.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace KMS.IntegrationTests;

public sealed class SqlDocumentTests
{
    [SqlServerFact]
    public async Task RegistryIsDepartmentScopedAndPublishesCompleteImmutableVersions()
    {
        var connection = new SqlConnectionStringBuilder(Environment.GetEnvironmentVariable("KMS_TEST_SQL"))
        {
            InitialCatalog = $"KmsTest_{Guid.NewGuid():N}"
        };
        using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Development");
            builder.UseSetting("Documents:MaxFileBytes", "128");
            builder.UseSetting("ConnectionStrings:Kms", connection.ConnectionString);
            builder.UseSetting("Jwt:SigningKey", Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)));
        });
        using var scope = factory.Services.CreateScope();
        var services = scope.ServiceProvider;
        var db = services.GetRequiredService<KmsDbContext>();
        await db.Database.MigrateAsync();
        var password = Convert.ToHexString(RandomNumberGenerator.GetBytes(32)) + "a1!";
        const string adminEmail = "admin@example.invalid";
        await services.GetRequiredService<AdminBootstrap>().CreateAsync(adminEmail, password, default);
        var u = new University { Id = Guid.NewGuid(), Name = "U" };
        var f = new Faculty { Id = Guid.NewGuid(), UniversityId = u.Id, Name = "F" };
        var a = new Department { Id = Guid.NewGuid(), FacultyId = f.Id, Name = "A" };
        var b = new Department { Id = Guid.NewGuid(), FacultyId = f.Id, Name = "B" };
        db.AddRange(u, f, a, b);
        await db.SaveChangesAsync();

        var users = services.GetRequiredService<UserManager<ApplicationUser>>();
        var admin = (await users.FindByEmailAsync(adminEmail))!.Id;
        async Task<(HttpClient Client, Guid Id)> Account(string alias, Department department, string role)
        {
            var email = alias + "@example.invalid";
            var account = await services.GetRequiredService<AccountAdministration>()
                .SaveAsync(admin, null, email, department.Id, role, true, default);
            Assert.Equal(AccountResult.Saved, account.Result);
            var user = (await users.FindByEmailAsync(email))!;
            Assert.True((await users.AddPasswordAsync(user, password)).Succeeded);
            var client = factory.CreateClient(new() { BaseAddress = new Uri("https://localhost"), HandleCookies = false });
            using var login = await client.PostAsJsonAsync("/api/v1/auth/login", new { email, password });
            login.EnsureSuccessStatusCode();
            var token = await login.Content.ReadFromJsonAsync<TokenResponse>();
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token!.AccessToken);
            return (client, user.Id);
        }
        var (head, headId) = await Account("head", a, "DepartmentHead");
        var (secretary, secretaryId) = await Account("secretary", a, "DepartmentSecretary");
        var (teacher, _) = await Account("teacher", a, "Teacher");
        var (outside, _) = await Account("outside", b, "DepartmentHead");
        const string root = "/api/v1/documents";
        static MultipartFormDataContent Form(byte[] bytes, int? expected = null, string name = "minutes.pdf",
            string type = "application/pdf")
        {
            var form = new MultipartFormDataContent();
            if (expected.HasValue) form.Add(new StringContent(expected.Value.ToString()), "expectedVersion");
            else
            {
                form.Add(new StringContent("Meeting minutes"), "title");
                form.Add(new StringContent("Minutes"), "category");
            }
            var file = new ByteArrayContent(bytes);
            file.Headers.ContentType = new MediaTypeHeaderValue(type);
            form.Add(file, "file", name);
            return form;
        }

        byte[] first = "%PDF-1.4\nfirst\n%%EOF"u8.ToArray();
        byte[] second = "%PDF-1.4\nsecond\n%%EOF"u8.ToArray();
        using var guest = factory.CreateClient(new() { BaseAddress = new Uri("https://localhost") });
        Assert.Equal(HttpStatusCode.Unauthorized, (await guest.GetAsync(root)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await teacher.PostAsync(root, Form(first))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await secretary.PostAsync(root, Form("wrong"u8.ToArray()))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await secretary.PostAsync(root, Form(first, name: "note.txt"))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await secretary.PostAsync(root, Form(first, type: "text/plain"))).StatusCode);
        Assert.Equal(HttpStatusCode.RequestEntityTooLarge, (await secretary.PostAsync(root, Form(new byte[129]))).StatusCode);
        var created = await secretary.PostAsync(root, Form(first));
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var url = created.Headers.Location!.ToString();
        var versions = url + "/versions";
        var initial = (await head.GetFromJsonAsync<DocumentDetails>(url))!;
        Assert.Equal(a.Id, initial.Document.DepartmentId);
        Assert.Equal(secretaryId, initial.Document.AuthorId);
        Assert.Equal("Draft", initial.Document.Status);
        Assert.Equal(1, initial.Document.CurrentVersion);
        Assert.Single(initial.Versions);
        Assert.Equal(0, (await outside.GetFromJsonAsync<CalendarPage<DocumentSummary>>(root + "?category=Minutes"))!.Total);
        Assert.Equal(initial.Document.Id, Assert.Single((await head.GetFromJsonAsync<CalendarPage<DocumentSummary>>(
            root + "?category=Minutes&pageSize=1"))!.Items).Id);
        Assert.Equal(HttpStatusCode.NotFound, (await outside.GetAsync(url)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await outside.PostAsync(versions, Form(second, 1))).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await outside.GetAsync(versions + "/1/file")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await teacher.GetAsync(versions + "/1/file")).StatusCode);

        // Force a storage failure after the version counter has been advanced in the transaction.
        await db.Database.ExecuteSqlRawAsync("ALTER TABLE DocumentVersions ADD CONSTRAINT CK_Test_WriteFailure CHECK (FileName <> 'failure.pdf')");
        Assert.Equal(HttpStatusCode.InternalServerError,
            (await secretary.PostAsync(versions, Form(second, 1, "failure.pdf"))).StatusCode);
        Assert.Equal(1, (await head.GetFromJsonAsync<DocumentDetails>(url))!.Document.CurrentVersion);
        Assert.Equal(HttpStatusCode.NotFound, (await head.GetAsync(versions + "/2/file")).StatusCode);
        Assert.Equal(first, await head.GetByteArrayAsync(versions + "/1/file"));

        var writes = await Task.WhenAll(head.PostAsync(versions, Form(second, 1)), head.PostAsync(versions, Form(second, 1)));
        Assert.Single(writes, r => r.StatusCode == HttpStatusCode.Created);
        Assert.Single(writes, r => r.StatusCode == HttpStatusCode.Conflict);
        var details = (await secretary.GetFromJsonAsync<DocumentDetails>(url))!;
        Assert.Equal(2, details.Document.CurrentVersion);
        Assert.Equal(new[] { 1, 2 }, details.Versions.Select(v => v.Number));
        Assert.Equal(first.Length, details.Versions[0].Size);
        Assert.Equal(second.Length, details.Versions[1].Size);
        Assert.Equal(first, await head.GetByteArrayAsync(versions + "/1/file"));
        using var download = await head.GetAsync(versions + "/2/file");
        Assert.Equal("attachment", download.Content.Headers.ContentDisposition!.DispositionType);
        Assert.Equal("application/pdf", download.Content.Headers.ContentType!.MediaType);
        Assert.Equal(second, await download.Content.ReadAsByteArrayAsync());
        var audit = await db.Set<OrganizationAudit>().Where(e => e.ResourceId == details.Document.Id)
            .OrderBy(e => e.Id).ToListAsync();
        Assert.Equal(new[] { secretaryId, headId }, audit.Select(e => e.ActorId));
        Assert.Equal(details.Versions.Select(v => v.UploadedAt), audit.Select(e => e.At));
        Assert.Equal(new[] { "Version:1", "Version:2" }, audit.Select(e => e.Action));

        var (outsideSecretary, _) = await Account("outsideSecretary", b, "DepartmentSecretary");
        const string archive = root + "/archive";
        Assert.Equal(HttpStatusCode.Unauthorized, (await guest.GetAsync(archive)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await teacher.GetAsync(archive)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await head.PostAsJsonAsync(url + "/archive", new { expectedVersion = 2 })).StatusCode);
        var (submitter, submitterId) = await Account("submitter", a, "DepartmentSecretary");
        await VerifyReviewWorkflow(url, submitter, submitterId, head, headId, outside, outsideSecretary,
            expected => Form(first, expected), first, second);

        var approved = (await head.GetFromJsonAsync<DocumentDetails>(url))!;
        var current = new { expectedVersion = approved.Document.CurrentVersion };
        Assert.Equal(0, (await secretary.GetFromJsonAsync<CalendarPage<DocumentSummary>>(archive))!.Total);
        Assert.Equal(HttpStatusCode.Forbidden, (await secretary.PostAsJsonAsync(url + "/archive", current)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await outside.PostAsJsonAsync(url + "/archive", current)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await head.PostAsJsonAsync(url + "/archive", new { expectedVersion = 2 })).StatusCode);
        var archives = await Task.WhenAll(head.PostAsJsonAsync(url + "/archive", current), head.PostAsJsonAsync(url + "/archive", current));
        Assert.Single(archives, r => r.StatusCode == HttpStatusCode.NoContent);
        Assert.Single(archives, r => r.StatusCode == HttpStatusCode.Conflict);
        Assert.Equal(0, (await head.GetFromJsonAsync<CalendarPage<DocumentSummary>>(root))!.Total);
        var page = (await secretary.GetFromJsonAsync<CalendarPage<DocumentSummary>>(archive + "?category=Minutes&pageSize=1"))!;
        Assert.Equal(1, page.Total);
        Assert.Equal(approved.Document.Id, Assert.Single(page.Items).Id);
        Assert.Equal(0, (await outside.GetFromJsonAsync<CalendarPage<DocumentSummary>>(archive))!.Total);
        Assert.Equal(HttpStatusCode.NotFound, (await outsideSecretary.GetAsync(url)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await outside.GetAsync(versions + "/1/file")).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await secretary.PostAsync(versions, Form(second, 3))).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await secretary.PostAsJsonAsync(url + "/submit", current)).StatusCode);
        var archived = (await secretary.GetFromJsonAsync<DocumentDetails>(url))!;
        Assert.Equal(approved.Document with { Status = "Archived" }, archived.Document);
        Assert.Equal(approved.Versions.ToArray(), archived.Versions.ToArray());
        Assert.Equal(approved.ReviewHistory, archived.ReviewHistory.SkipLast(1));
        var entry = archived.ReviewHistory.Last();
        Assert.Equal(("Archived", 3, headId), (entry.Status, entry.Version, entry.ActorId));
        Assert.Equal(first, await secretary.GetByteArrayAsync(versions + "/1/file"));
        Assert.Equal(second, await secretary.GetByteArrayAsync(versions + "/2/file"));
        Assert.Equal(first, await secretary.GetByteArrayAsync(versions + "/3/file"));

        const string inbox = "/api/v1/notifications";
        var submissions = (await head.GetFromJsonAsync<CalendarPage<NotificationInfo>>(inbox))!;
        Assert.Equal(new[] { 2, 3 }, submissions.Items.Select(n => n.Version).Order());
        Assert.All(submissions.Items, n => Assert.Equal(("DocumentSubmitted", initial.Document.Id), (n.Kind, n.ResourceId)));
        foreach (var recipient in new[] { secretary, submitter })
        {
            var notices = (await recipient.GetFromJsonAsync<CalendarPage<NotificationInfo>>(inbox))!.Items;
            Assert.Equal(3, notices.Count);
            Assert.All(notices, n => Assert.Equal(initial.Document.Id, n.ResourceId));
            Assert.Contains(notices, n => n.Kind == "DocumentReturnedForRevision" && n.Version == 2);
            Assert.Contains(notices, n => n.Kind == "DocumentApproved" && n.Version == 3);
            Assert.Contains(notices, n => n.Kind == "DocumentArchived" && n.Version == 3);
        }
        foreach (var unrelated in new[] { teacher, outside, outsideSecretary })
            Assert.Empty((await unrelated.GetFromJsonAsync<CalendarPage<NotificationInfo>>(inbox))!.Items);
    }

    private static async Task VerifyReviewWorkflow(string url, HttpClient secretary, Guid secretaryId,
        HttpClient head, Guid headId, HttpClient outsideHead, HttpClient outsideSecretary,
        Func<int, MultipartFormDataContent> revision, byte[] revisedFile, byte[] returnedFile)
    {
        var v2 = new { expectedVersion = 2 };
        var v3 = new { expectedVersion = 3 };
        const string reason = "Correct the meeting date";
        var correction = new { expectedVersion = 2, comment = reason };
        async Task Check(HttpClient actor, string action, object input, HttpStatusCode expected)
        {
            using var response = await actor.PostAsJsonAsync($"{url}/{action}", input);
            Assert.Equal(expected, response.StatusCode);
        }

        await Check(head, "approve", v2, HttpStatusCode.Conflict);
        await Check(head, "submit", v2, HttpStatusCode.Forbidden);
        await Check(outsideSecretary, "submit", v2, HttpStatusCode.NotFound);
        await Check(secretary, "submit", v2, HttpStatusCode.NoContent);
        await Check(secretary, "submit", v2, HttpStatusCode.Conflict);
        await Check(secretary, "approve", v2, HttpStatusCode.Forbidden);
        await Check(secretary, "return", correction, HttpStatusCode.Forbidden);
        await Check(outsideHead, "approve", v2, HttpStatusCode.NotFound);
        await Check(outsideHead, "return", correction, HttpStatusCode.NotFound);
        Assert.Equal(HttpStatusCode.Conflict, (await secretary.PostAsync(url + "/versions", revision(2))).StatusCode);
        await Check(head, "return", new { expectedVersion = 2, comment = " " }, HttpStatusCode.BadRequest);
        await Check(head, "return", correction, HttpStatusCode.NoContent);
        Assert.Equal("ReturnedForRevision", (await secretary.GetFromJsonAsync<DocumentDetails>(url))!.Document.Status);
        await Check(secretary, "submit", v2, HttpStatusCode.Conflict);
        Assert.Equal(HttpStatusCode.Created, (await secretary.PostAsync(url + "/versions", revision(2))).StatusCode);
        Assert.Equal("Draft", (await head.GetFromJsonAsync<DocumentDetails>(url))!.Document.Status);
        await Check(secretary, "submit", v3, HttpStatusCode.NoContent);
        await Check(head, "approve", v2, HttpStatusCode.Conflict);
        await Check(head, "return", correction, HttpStatusCode.Conflict);
        var approvals = await Task.WhenAll(head.PostAsJsonAsync(url + "/approve", v3), head.PostAsJsonAsync(url + "/approve", v3));
        Assert.Single(approvals, r => r.StatusCode == HttpStatusCode.NoContent);
        Assert.Single(approvals, r => r.StatusCode == HttpStatusCode.Conflict);
        await Check(head, "return", new { expectedVersion = 3, comment = reason }, HttpStatusCode.Conflict);
        var final = (await secretary.GetFromJsonAsync<DocumentDetails>(url))!;
        Assert.Equal(HttpStatusCode.Conflict, (await secretary.PostAsync(url + "/versions", revision(3))).StatusCode);
        Assert.Equal("Approved", final.Document.Status);
        Assert.Equal(3, final.Document.CurrentVersion);
        Assert.Equal(new[] { "Submitted", "ReturnedForRevision", "Submitted", "Approved" }, final.ReviewHistory.Select(e => e.Status));
        Assert.Equal(new[] { 2, 2, 3, 3 }, final.ReviewHistory.Select(e => e.Version));
        Assert.Equal(new[] { secretaryId, headId, secretaryId, headId }, final.ReviewHistory.Select(e => e.ActorId));
        Assert.Equal(reason, final.ReviewHistory[1].Comment);
        Assert.Equal(returnedFile, await head.GetByteArrayAsync(url + "/versions/2/file"));
        Assert.Equal(revisedFile, await head.GetByteArrayAsync(url + "/versions/3/file"));
    }
}
