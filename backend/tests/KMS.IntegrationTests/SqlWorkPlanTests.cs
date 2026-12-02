using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using KMS.Api.Auth;
using KMS.Application.Academic;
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

public sealed class SqlWorkPlanTests
{
    [SqlServerFact]
    public async Task OwnerRevisesAndDepartmentHeadApprovesOnlyTheSubmittedVersion()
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

        const string root = "/api/v1/work-plans";
        using var owner = await SignIn("owner", a, "Teacher");
        using var peer = await SignIn("peer", a, "Teacher");
        using var head = await SignIn("head", a, "DepartmentHead");
        using var foreign = await SignIn("foreign", b, "DepartmentHead");
        using var secretary = await SignIn("secretary", a, "DepartmentSecretary");
        using var guest = factory.CreateClient(new() { BaseAddress = new Uri("https://localhost") });
        Assert.Equal(HttpStatusCode.Unauthorized, (await guest.GetAsync(root)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await secretary.GetAsync(root)).StatusCode);

        var request = new { academicYearId = year.Id };
        using var created = await owner.PostAsJsonAsync(root, request);
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        string url = created.Headers.Location!.ToString();
        Assert.Equal(HttpStatusCode.Conflict, (await owner.PostAsJsonAsync(root, request)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await peer.GetAsync(url)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await head.GetAsync(url)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await owner.PostAsJsonAsync(url + "/submit", new { version = 1 })).StatusCode);

        static object Edit(int version, string planned) => new { version, activities = new[] {
            new { category = "Scientific", description = "Prepare article", plannedResult = planned, actualResult = (string?)null }
        }};
        Assert.Equal(HttpStatusCode.NotFound, (await peer.PutAsJsonAsync(url, Edit(1, "Other"))).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await owner.PutAsJsonAsync(url, Edit(1, "Draft"))).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await owner.PostAsJsonAsync(url + "/submit", new { version = 2 })).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await owner.PutAsJsonAsync(url, Edit(3, "Locked"))).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await owner.PostAsJsonAsync(url + "/approve", new { version = 3 })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await foreign.PostAsJsonAsync(url + "/approve", new { version = 3 })).StatusCode);
        Assert.Empty((await foreign.GetFromJsonAsync<CalendarPage<PlanSummary>>(root))!.Items);
        Assert.Single((await head.GetFromJsonAsync<CalendarPage<PlanSummary>>(root))!.Items);
        Assert.Equal(HttpStatusCode.BadRequest, (await head.PostAsJsonAsync(url + "/return", new { version = 3, comment = " " })).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await head.PostAsJsonAsync(url + "/return", new { version = 3, comment = "Specify journal" })).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await head.PostAsJsonAsync(url + "/approve", new { version = 4 })).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await owner.PutAsJsonAsync(url, Edit(4, "Submit to journal"))).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await owner.PostAsJsonAsync(url + "/submit", new { version = 5 })).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await head.PostAsJsonAsync(url + "/approve", new { version = 3 })).StatusCode);
        var decisions = await Task.WhenAll(head.PostAsJsonAsync(url + "/approve", new { version = 6 }),
            head.PostAsJsonAsync(url + "/approve", new { version = 6 }));
        Assert.Single(decisions, r => r.StatusCode == HttpStatusCode.NoContent);
        Assert.Single(decisions, r => r.StatusCode == HttpStatusCode.Conflict);
        Assert.Equal(HttpStatusCode.Conflict, (await owner.PutAsJsonAsync(url, Edit(7, "Overwrite"))).StatusCode);
        var final = (await owner.GetFromJsonAsync<PlanDetails>(url))!;
        Assert.Equal("Approved", final.Plan.Status);
        Assert.Equal(7, final.Plan.Version);
        Assert.Equal("Submit to journal", Assert.Single(final.Activities).PlannedResult);
        Assert.Equal("Specify journal", final.History.Single(e => e.Version == 4).Comment);
        Assert.Equal(new[] { "Draft", "Draft", "Submitted", "ReturnedForRevision", "ReturnedForRevision", "Submitted", "Approved" },
            final.History.Select(e => e.Status));
        var peerId = await db.Set<Teacher>().Where(t => t.Email == "peer@example.invalid").Select(t => t.Id).SingleAsync();
        var headRequest = new { academicYearId = year.Id, teacherId = peerId };
        Assert.Equal(HttpStatusCode.Forbidden, (await owner.PostAsJsonAsync(root, headRequest)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await foreign.PostAsJsonAsync(root, headRequest)).StatusCode);
        using var headCreated = await head.PostAsJsonAsync(root, headRequest);
        Assert.Equal(HttpStatusCode.Created, headCreated.StatusCode);
        var peerUrl = headCreated.Headers.Location!.ToString();
        Assert.Equal(HttpStatusCode.NotFound, (await owner.DeleteAsync(peerUrl + "?version=1")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await foreign.PutAsJsonAsync(peerUrl, Edit(1,"Foreign"))).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await head.PutAsJsonAsync(peerUrl, Edit(1,"Head edit"))).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await head.DeleteAsync(peerUrl + "?version=1")).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await peer.DeleteAsync(peerUrl + "?version=2")).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await owner.DeleteAsync(url + "?version=7")).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await owner.PostAsJsonAsync(url + "/reopen", new {version = 7})).StatusCode);
        year.ClosedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync();
        Assert.Equal(HttpStatusCode.Conflict, (await peer.PostAsJsonAsync(root, request)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await head.DeleteAsync(url + "?version=8")).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await owner.PutAsJsonAsync(url, Edit(8,"Closed"))).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await head.GetAsync(url)).StatusCode);
    }
}
