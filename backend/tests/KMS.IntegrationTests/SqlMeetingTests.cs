using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using KMS.Api.Auth;
using KMS.Application.Academic;
using KMS.Application.Meetings;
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

public sealed class SqlMeetingTests
{
    [SqlServerFact]
    public async Task MeetingRecordsRespectDepartmentMembershipInvitationAndVersion()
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
        var (head, _) = await Account("head", a, "DepartmentHead");
        var (secretary, _) = await Account("secretary", a, "DepartmentSecretary");
        var (teacher, memberId) = await Account("teacher", a, "Teacher");
        var (foreign, foreignId) = await Account("foreign", b, "DepartmentHead");
        const string root = "/api/v1/meetings";
        var startsAt = new DateTimeOffset(2027, 1, 22, 13, 30, 0, TimeSpan.FromHours(4));
        var create = new { departmentId = a.Id, title = "Semestr iclası", startsAt };
        using var guest = factory.CreateClient(new() { BaseAddress = new Uri("https://localhost") });
        Assert.Equal(HttpStatusCode.Unauthorized, (await guest.GetAsync(root)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await teacher.PostAsJsonAsync(root, create)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await foreign.PostAsJsonAsync(root, create)).StatusCode);
        using var created = await head.PostAsJsonAsync(root, create);
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var id = (await created.Content.ReadFromJsonAsync<Dictionary<string, Guid>>())!["id"];
        var url = $"{root}/{id}";
        Assert.Equal(HttpStatusCode.NotFound, (await teacher.GetAsync(url)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await foreign.GetAsync(url)).StatusCode);
        Assert.Equal(0, (await foreign.GetFromJsonAsync<CalendarPage<MeetingSummary>>(root + $"?departmentId={a.Id}"))!.Total);
        var topics = new { version = 1, items = new[] { new { topic = "Opening" }, new { topic = "Calendar" } } };
        Assert.Equal(HttpStatusCode.NotFound, (await foreign.PutAsJsonAsync(url + "/agenda", topics)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await secretary.PutAsJsonAsync(url + "/agenda", topics)).StatusCode);
        var participant = new ParticipantInput(memberId, "Invited");
        var people = url + "/participants";
        Assert.Equal(HttpStatusCode.NotFound, (await head.PutAsJsonAsync(people,
            new { version = 2, participants = new[] { participant, new ParticipantInput(foreignId, "Invited") } })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await head.PutAsJsonAsync(people,
            new { version = 2, participants = new[] { participant, participant } })).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await head.PutAsJsonAsync(people,
            new { version = 2, participants = new[] { participant } })).StatusCode);
        Assert.Equal(id, Assert.Single((await teacher.GetFromJsonAsync<CalendarPage<MeetingSummary>>(root))!.Items).Id);
        Assert.Equal(HttpStatusCode.NoContent, (await secretary.PutAsJsonAsync(people,
            new { version = 3, participants = new[] { participant with { Attendance = "Present" } } })).StatusCode);
        var minutes = new { version = 4, text = "Calendar reviewed." };
        Assert.Equal(HttpStatusCode.Forbidden, (await teacher.PutAsJsonAsync(url + "/minutes", minutes)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await foreign.PutAsJsonAsync(url + "/minutes", minutes)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await secretary.PutAsJsonAsync(url + "/minutes", minutes)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await head.PutAsJsonAsync(url + "/minutes", minutes)).StatusCode);
        using var decision = await head.PostAsJsonAsync(url + "/decisions", new { version = 5, text = "Adopt calendar." });
        Assert.Equal(HttpStatusCode.Created, decision.StatusCode);
        var decisionId = (await decision.Content.ReadFromJsonAsync<Dictionary<string, Guid>>())!["id"];
        var update = new { version = 6, text = "Adopt revised calendar." };
        Assert.Equal(HttpStatusCode.NotFound, (await foreign.PutAsJsonAsync($"{url}/decisions/{decisionId}", update)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await secretary.PutAsJsonAsync($"{url}/decisions/{decisionId}", update)).StatusCode);
        var details = (await teacher.GetFromJsonAsync<MeetingDetails>(url))!;
        Assert.Equal(new[] { "Opening", "Calendar" }, details.Agenda);
        Assert.Equal(participant with { Attendance = "Present" }, Assert.Single(details.Participants));
        Assert.Equal(minutes.text, details.Minutes);
        Assert.Equal(new DecisionInfo(decisionId, update.text), Assert.Single(details.Decisions));
        Assert.Equal(startsAt.ToUniversalTime(), details.Meeting.StartsAt);
        Assert.Equal(7, details.Meeting.Version);
        Assert.Equal(HttpStatusCode.NoContent, (await head.PutAsJsonAsync(people,
            new { version = 7, participants = Array.Empty<ParticipantInput>() })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await teacher.GetAsync(url)).StatusCode);
        Assert.Equal(0, (await teacher.GetFromJsonAsync<CalendarPage<MeetingSummary>>(root))!.Total);
        Assert.Equal(8, await db.Set<OrganizationAudit>().CountAsync(x => x.ResourceType == "Meeting" && x.ResourceId == id));
        head.Dispose();
        secretary.Dispose();
        teacher.Dispose();
        foreign.Dispose();
    }
}
