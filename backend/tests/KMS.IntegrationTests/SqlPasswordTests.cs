using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Threading.Channels;
using KMS.Api.Auth;
using KMS.Domain.Organization;
using KMS.Infrastructure.Identity;
using KMS.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace KMS.IntegrationTests;

public sealed class SqlPasswordTests
{
    private sealed class TestMailbox : IRecoveryMail
    {
        public bool IsConfigured => true;
        public Channel<(string Email, string Token)> Messages { get; } = Channel.CreateUnbounded<(string, string)>();
        public Task SendAsync(string email, string token, CancellationToken ct) =>
            Messages.Writer.WriteAsync((email, token), ct).AsTask();
    }

    [SqlServerFact]
    public async Task ChangeAndRecoveryInvalidateEveryExistingLogin()
    {
        var connection = new SqlConnectionStringBuilder(Environment.GetEnvironmentVariable("KMS_TEST_SQL"))
        {
            InitialCatalog = $"KmsTest_{Guid.NewGuid():N}"
        };
        var mailbox = new TestMailbox();
        using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Development");
            builder.UseSetting("ConnectionStrings:Kms", connection.ConnectionString);
            builder.UseSetting("Jwt:SigningKey", Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)));
            builder.ConfigureServices(s => s.AddSingleton<IRecoveryMail>(mailbox));
        });
        using var client = factory.CreateClient(new() { BaseAddress = new Uri("https://localhost"), HandleCookies = false });
        using var scope = factory.Services.CreateScope();
        await scope.ServiceProvider.GetRequiredService<KmsDbContext>().Database.MigrateAsync();
        const string email = "password@example.invalid";
        static string Password() => Convert.ToHexString(RandomNumberGenerator.GetBytes(32)) + "a1!";
        var original = Password();
        var changed = Password();
        var recovered = Password();
        await scope.ServiceProvider.GetRequiredService<AdminBootstrap>().CreateAsync(email, original, default);

        async Task<(string Access, string Cookie)> Login(string password)
        {
            using var result = await client.PostAsJsonAsync("/api/v1/auth/login", new { email, password });
            result.EnsureSuccessStatusCode();
            var token = await result.Content.ReadFromJsonAsync<TokenResponse>();
            return (token!.AccessToken, result.Headers.GetValues("Set-Cookie").Single().Split(';')[0]);
        }
        async Task AssertClosed((string Access, string Cookie) session)
        {
            using var profile = new HttpRequestMessage(HttpMethod.Get, "/api/v1/auth/me");
            profile.Headers.Authorization = new AuthenticationHeaderValue("Bearer", session.Access);
            Assert.Equal(HttpStatusCode.Unauthorized, (await client.SendAsync(profile)).StatusCode);
            using var refresh = new HttpRequestMessage(HttpMethod.Post, "/api/v1/auth/refresh");
            refresh.Headers.Add("Cookie", session.Cookie);
            refresh.Headers.Add("X-KMS-CSRF", "1");
            Assert.Equal(HttpStatusCode.Unauthorized, (await client.SendAsync(refresh)).StatusCode);
        }

        var first = await Login(original);
        var second = await Login(original);
        var update = new { currentPassword = original, newPassword = changed };
        const string changePath = "/api/v1/auth/change-password";
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.PostAsJsonAsync(changePath, update)).StatusCode);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", first.Access);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync(changePath,
            new { currentPassword = recovered, newPassword = changed })).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await client.PostAsJsonAsync(changePath, update)).StatusCode);
        client.DefaultRequestHeaders.Authorization = null;
        await AssertClosed(first);
        await AssertClosed(second);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.PostAsJsonAsync("/api/v1/auth/login",
            new { email, password = original })).StatusCode);

        first = await Login(changed);
        second = await Login(changed);
        const string forgot = "/api/v1/auth/forgot-password";
        using var unknown = await client.PostAsJsonAsync(forgot, new { email = "unknown@example.invalid" });
        using var known = await client.PostAsJsonAsync(forgot, new { email });
        Assert.Equal(HttpStatusCode.Accepted, known.StatusCode);
        Assert.Equal(known.StatusCode, unknown.StatusCode);
        Assert.Equal(await unknown.Content.ReadAsStringAsync(), await known.Content.ReadAsStringAsync());
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        var message = await mailbox.Messages.Reader.ReadAsync(timeout.Token);
        Assert.Equal(email, message.Email);

        const string reset = "/api/v1/auth/reset-password";
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync(reset,
            new { email, token = "invalid", newPassword = recovered })).StatusCode);
        var request = new { email, token = message.Token, newPassword = recovered };
        Assert.Equal(HttpStatusCode.NoContent, (await client.PostAsJsonAsync(reset, request)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync(reset, request)).StatusCode);
        await AssertClosed(first);
        await AssertClosed(second);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.PostAsJsonAsync("/api/v1/auth/login",
            new { email, password = changed })).StatusCode);
        var admin = await Login(recovered);
        var db = scope.ServiceProvider.GetRequiredService<KmsDbContext>();
        Assert.Equal(1, await db.AccountAudits.CountAsync(a => a.Action == "PasswordChanged"));
        Assert.Equal(1, await db.AccountAudits.CountAsync(a => a.Action == "PasswordReset"));

        var university = new University { Id = Guid.NewGuid(), Name = "Test University" };
        var faculty = new Faculty { Id = Guid.NewGuid(), UniversityId = university.Id, Name = "Test Faculty" };
        var department = new Department { Id = Guid.NewGuid(), FacultyId = faculty.Id, Name = "Test Department" };
        db.AddRange(university, faculty, department);
        await db.SaveChangesAsync();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", admin.Access);
        const string teacherEmail = "teacher@example.invalid";
        var create = new { email = teacherEmail, departmentId = department.Id, role = "Teacher" };
        using var created = await client.PostAsJsonAsync("/api/v1/accounts", create);
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var teacherId = (await created.Content.ReadFromJsonAsync<Dictionary<string, Guid>>())!["id"];
        Assert.Equal(HttpStatusCode.Conflict, (await client.PostAsJsonAsync("/api/v1/accounts", create)).StatusCode);
        await client.PostAsJsonAsync(forgot, new { email = teacherEmail });
        var invitation = await mailbox.Messages.Reader.ReadAsync(timeout.Token);
        var teacherPassword = Password();
        Assert.Equal(HttpStatusCode.NoContent, (await client.PostAsJsonAsync(reset,
            new { email = teacherEmail, token = invitation.Token, newPassword = teacherPassword })).StatusCode);
        using var teacherLogin = await client.PostAsJsonAsync("/api/v1/auth/login", new { email = teacherEmail, password = teacherPassword });
        teacherLogin.EnsureSuccessStatusCode();
        var teacherAccess = (await teacherLogin.Content.ReadFromJsonAsync<TokenResponse>())!.AccessToken;
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", teacherAccess);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.PostAsJsonAsync("/api/v1/accounts", create)).StatusCode);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", admin.Access);
        Assert.Equal(HttpStatusCode.NoContent, (await client.PutAsJsonAsync($"/api/v1/accounts/{teacherId}/access",
            new { departmentId = department.Id, role = "DepartmentSecretary", isActive = false })).StatusCode);
        Assert.Equal(1, await db.AccountAudits.CountAsync(a => a.AccountId == teacherId && a.Action == "AccountAccessChanged"));
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", teacherAccess);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/v1/auth/me")).StatusCode);
    }
}
