using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using KMS.Api.Auth;
using KMS.Application.Academic;
using KMS.Application.Research;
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

public sealed class SqlResearchTests
{
    [SqlServerFact]
    public async Task TeacherOwnsActivitiesAndHeadReadsOnlyDepartmentRecords()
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
        async Task<HttpClient> SignIn(string alias, Department department, string role, bool link = true)
        {
            var email = alias + "@example.invalid";
            var account = await scope.ServiceProvider.GetRequiredService<AccountAdministration>()
                .SaveAsync(adminId, null, email, department.Id, role, true, default);
            Assert.Equal(AccountResult.Saved, account.Result);
            var user = (await users.FindByEmailAsync(email))!;
            Assert.True((await users.AddPasswordAsync(user, password)).Succeeded);
            if (role == "Teacher" && link)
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

        const string root = "/api/v1/scientific-activities";
        using var owner = await SignIn("owner", a, "Teacher");
        using var peer = await SignIn("peer", a, "Teacher");
        using var head = await SignIn("head", a, "DepartmentHead");
        using var foreignTeacher = await SignIn("outside", b, "Teacher");
        using var foreignHead = await SignIn("foreignhead", b, "DepartmentHead");
        using var secretary = await SignIn("secretary", a, "DepartmentSecretary");
        using var unlinked = await SignIn("unlinked", a, "Teacher", false);
        using var guest = factory.CreateClient(new() { BaseAddress = new Uri("https://localhost") });
        Assert.Equal(HttpStatusCode.Unauthorized, (await guest.GetAsync(root)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await secretary.GetAsync(root)).StatusCode);

        var addition = new { firstName = "Ayla", lastName = "Aliyeva", email = "ayla@staff.example.invalid", role = "Teacher" };
        Assert.Equal(HttpStatusCode.Forbidden, (await owner.PostAsJsonAsync("/api/v1/staff", addition)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await secretary.PostAsJsonAsync("/api/v1/staff", addition)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await head.PostAsJsonAsync("/api/v1/staff", new { addition.firstName, addition.lastName, addition.email, role = "DepartmentHead" })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await head.PostAsJsonAsync("/api/v1/staff", new { addition.firstName, addition.lastName, addition.email, addition.role, departmentId = b.Id })).StatusCode);
        Assert.Equal(HttpStatusCode.Created, (await head.PostAsJsonAsync("/api/v1/staff", addition)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await foreignHead.PostAsJsonAsync("/api/v1/staff", addition)).StatusCode);
        var profile = await db.Set<Teacher>().SingleAsync(t => t.Email == addition.email);
        Assert.Equal(a.Id, profile.DepartmentId);
        Assert.Equal((await users.FindByEmailAsync(addition.email))!.Id, profile.ApplicationUserId);
        Assert.DoesNotContain(addition.email, await foreignHead.GetStringAsync("/api/v1/staff"));

        var teacherAccount = (await users.FindByEmailAsync("owner@example.invalid"))!.Id;
        var outsiderAccount = (await users.FindByEmailAsync("outside@example.invalid"))!.Id;
        const string send = "/api/v1/notifications/send";
        const string inbox = "/api/v1/notifications?unreadOnly=true";
        var direct = new { all = false, recipientIds = new[] { teacherAccount }, message = "Fərdi mesaj" };
        Assert.Equal(HttpStatusCode.Forbidden, (await owner.PostAsJsonAsync(send, direct)).StatusCode);
        var choices = await head.GetFromJsonAsync<List<KMS.Infrastructure.Notifications.NoticeRecipient>>("/api/v1/notifications/recipients");
        Assert.Contains(choices!, r => r.Id == teacherAccount);
        Assert.DoesNotContain(choices!, r => r.Id == outsiderAccount);
        var invalid = new { all = false, recipientIds = new[] { teacherAccount, outsiderAccount }, message = "Invalid" };
        Assert.Equal(HttpStatusCode.BadRequest, (await head.PostAsJsonAsync(send, invalid)).StatusCode);
        Assert.Equal(0, (await owner.GetFromJsonAsync<CalendarPage<KMS.Application.Notifications.NotificationInfo>>(inbox))!.Total);
        (await head.PostAsJsonAsync(send, direct)).EnsureSuccessStatusCode();
        (await head.PostAsJsonAsync(send, new { all = true, recipientIds = Array.Empty<Guid>(), message = "Ümumi mesaj" })).EnsureSuccessStatusCode();
        Assert.Equal(2, (await owner.GetFromJsonAsync<CalendarPage<KMS.Application.Notifications.NotificationInfo>>(inbox))!.Total);
        Assert.Equal(1, (await secretary.GetFromJsonAsync<CalendarPage<KMS.Application.Notifications.NotificationInfo>>(inbox))!.Total);
        Assert.Equal(0, (await foreignTeacher.GetFromJsonAsync<CalendarPage<KMS.Application.Notifications.NotificationInfo>>(inbox))!.Total);

        var date = new DateOnly(2026, 9, 1);
        object Entry(string category) => new { category, title = category + " record", activityDate = date,
            organization = "University", reference = "REF-1", description = "Research activity" };
        async Task<Guid> Create(HttpClient client, string category)
        {
            using var response = await client.PostAsJsonAsync(root, Entry(category));
            Assert.Equal(HttpStatusCode.Created, response.StatusCode);
            var id = (await response.Content.ReadFromJsonAsync<Dictionary<string, Guid>>())!["id"];
            Assert.EndsWith($"/scientific-activities/{id}", response.Headers.Location!.ToString());
            return id;
        }

        var article = await Create(owner, "Article");
        foreach (var category in new[] { "Conference", "TeachingAid", "Grant", "MethodicalGuide" })
        {
            var id = await Create(owner, category);
            Assert.Equal(category, (await owner.GetFromJsonAsync<ActivityInfo>($"{root}/{id}"))!.Category);
        }
        var peerId = await Create(peer, "TeachingAid");
        var outsideId = await Create(foreignTeacher, "Grant");
        var outside = (await foreignTeacher.GetFromJsonAsync<ActivityInfo>($"{root}/{outsideId}"))!;
        var invalidCoauthor = new { category = "Book", title = "Shared title", activityDate = date, coauthorIds = new[] { outside.TeacherId } };
        Assert.Equal(HttpStatusCode.BadRequest, (await owner.PostAsJsonAsync(root, invalidCoauthor)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await owner.GetAsync("/api/v1/staff")).StatusCode);
        var staffEdit = new { birthDate = "1990-01-01", employmentStart = "2020-01-01" };
        Assert.Equal(HttpStatusCode.NotFound, (await head.PutAsJsonAsync($"/api/v1/staff/profile/{outside.TeacherId}", staffEdit)).StatusCode);
        var path = $"{root}/{article}";
        var original = (await head.GetFromJsonAsync<ActivityInfo>(path))!;
        Assert.Equal("University", original.Publisher);
        Assert.Equal(5, (await owner.GetFromJsonAsync<CalendarPage<ActivityInfo>>(root))!.Total);
        Assert.Equal(5, (await head.GetFromJsonAsync<CalendarPage<ActivityInfo>>(root))!.Total);
        var shared = Assert.Single((await head.GetFromJsonAsync<CalendarPage<ActivityInfo>>(root + "?category=TeachingAid"))!.Items);
        Assert.Equal(2, shared.Authors.Count);
        Assert.Equal(HttpStatusCode.BadRequest, (await owner.PostAsJsonAsync(root,Entry("Project"))).StatusCode);
        var filtered = await head.GetFromJsonAsync<CalendarPage<ActivityInfo>>($"{root}?teacherId={original.TeacherId}&category=Article");
        Assert.Equal(article, Assert.Single(filtered!.Items).Id);
        Assert.Equal(0, (await foreignHead.GetFromJsonAsync<CalendarPage<ActivityInfo>>($"{root}?teacherId={original.TeacherId}"))!.Total);
        Assert.Equal(HttpStatusCode.OK, (await head.GetAsync($"{root}/{peerId}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await head.GetAsync($"{root}/{outsideId}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await peer.GetAsync(path)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await foreignHead.GetAsync(path)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await unlinked.PostAsJsonAsync(root, Entry("Article"))).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await head.PostAsJsonAsync(root, Entry("Grant"))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await owner.PostAsJsonAsync(root, Entry("Unknown"))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await owner.PostAsJsonAsync(root, new { teacherId = original.TeacherId,
            category = "Project", title = "Forged owner", activityDate = date })).StatusCode);

        var edit = new { category = "Article", title = "Revised title", activityDate = date, version = 1 };
        Assert.Equal(HttpStatusCode.Forbidden, (await head.PutAsJsonAsync(path, edit)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await peer.PutAsJsonAsync(path, edit)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await foreignTeacher.PutAsJsonAsync(path, edit)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await owner.PutAsJsonAsync(path, edit)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await owner.PutAsJsonAsync(path, edit)).StatusCode);
        var saved = (await head.GetFromJsonAsync<ActivityInfo>(path))!;
        Assert.Equal("Revised title", saved.Title);
        Assert.Equal(2, saved.Version);
        Assert.Equal(original.TeacherId, saved.TeacherId);
        var withExternal = new { category = "Article", title = saved.Title, activityDate = date, version = saved.Version,
            externalCoauthors = new[] { "Ayla  Xarici", "Ayla Xarici" } };
        Assert.Equal(HttpStatusCode.NoContent, (await owner.PutAsJsonAsync(path, withExternal)).StatusCode);
        var externalList = (await head.GetFromJsonAsync<CalendarPage<ActivityInfo>>(root + "?coauthorName=Ayla%20Xarici"))!;
        Assert.Equal("Ayla Xarici", Assert.Single(Assert.Single(externalList.Items).ExternalCoauthors));
        foreach (var format in new[] { "xlsx", "pdf" })
        {
            using var response = await owner.GetAsync(root + "/my-report?format=" + format);
            response.EnsureSuccessStatusCode();
            using var form = new MultipartFormDataContent();
            form.Add(new ByteArrayContent(await response.Content.ReadAsByteArrayAsync()), "file", "works." + format);
            using var preview = await owner.PostAsync(root + "/import/preview", form);
            preview.EnsureSuccessStatusCode();
            var entries = await preview.Content.ReadFromJsonAsync<List<KMS.Infrastructure.Research.ImportedWork>>();
            Assert.Equal(5, entries!.Count);
            Assert.Contains(entries, r => r.Title == "Revised title" && r.ActivityDate == "2026-09-01" && r.Authors.Contains("Ayla Xarici"));
        }
        Assert.Equal(HttpStatusCode.Forbidden, (await head.GetAsync(root + "/my-report?format=pdf")).StatusCode);
        var batch = new[] { Entry("Book"), Entry("Book") };
        for (var attempt = 0; attempt < 2; attempt++)
        {
            using var response = await owner.PostAsJsonAsync(root + "/import", batch);
            response.EnsureSuccessStatusCode();
            var counts = await response.Content.ReadFromJsonAsync<Dictionary<string,int>>();
            Assert.Equal(attempt == 0 ? 1 : 0, counts!["added"]);
        }
        Assert.Empty((await peer.GetFromJsonAsync<CalendarPage<ActivityInfo>>(root + "?category=Book"))!.Items);
    }
}
