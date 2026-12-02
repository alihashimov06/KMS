using System.Net;
using KMS.Application.Notifications;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using KMS.Api.Auth;
using KMS.Application.Academic;
using KMS.Application.Tasks;
using KMS.Domain.Organization;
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

public sealed class SqlTaskTests
{
    [SqlServerFact]
    public async Task TasksRespectDecisionOwnershipAssignmentAndExecutionState()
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
        var (first, firstId) = await Account("teacher1", a, "Teacher");
        var (second, secondId) = await Account("teacher2", a, "Teacher");
        var (foreign, foreignId) = await Account("foreign", b, "DepartmentHead");
        const string root = "/api/v1/tasks";
        foreach (var client in new[] {head, secretary, first, second, foreign})
        {
            Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync(root)).StatusCode);
            Assert.Equal(HttpStatusCode.NotFound, (await client.PostAsJsonAsync(root, new {title="Closed"})).StatusCode);
        }
        var eligible = "/api/v1/meetings/eligible-participants?departmentId=" + a.Id;
        Assert.Equal(HttpStatusCode.Forbidden, (await first.GetAsync(eligible)).StatusCode);
        Assert.Empty((await foreign.GetFromJsonAsync<List<TaskAssignee>>(eligible))!);
        Assert.Contains((await head.GetFromJsonAsync<List<TaskAssignee>>(eligible))!, p=>p.Id==firstId);
    }
}
