using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using KMS.Api.Auth;
using KMS.Application.Organization;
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

public sealed class SqlOrganizationTests
{
    [SqlServerFact]
    public async Task DirectoryEnforcesDepartmentScopeAndReferentialIntegrity()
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
        using var client = factory.CreateClient(new() { BaseAddress = new Uri("https://localhost"), HandleCookies = false });
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<KmsDbContext>();
        await db.Database.MigrateAsync();
        var password = Convert.ToHexString(RandomNumberGenerator.GetBytes(32)) + "a1!";
        const string admin = "admin@example.invalid";
        await scope.ServiceProvider.GetRequiredService<AdminBootstrap>().CreateAsync(admin, password, default);
        const string root = "/api/v1/";

        async Task Login(string email)
        {
            using var login = await client.PostAsJsonAsync(root + "auth/login", new { email, password });
            login.EnsureSuccessStatusCode();
            var token = await login.Content.ReadFromJsonAsync<TokenResponse>();
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token!.AccessToken);
        }

        async Task<Guid> Create(string path, object body)
        {
            using var response = await client.PostAsJsonAsync(root + path, body);
            Assert.Equal(HttpStatusCode.Created, response.StatusCode);
            var id = (await response.Content.ReadFromJsonAsync<Dictionary<string, Guid>>())!["id"];
            Assert.EndsWith($"/{path}/{id}", response.Headers.Location!.ToString());
            return id;
        }

        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync(root + "departments")).StatusCode);
        await Login(admin);
        var u = await Create("universities", new { name = " University A " });
        var v = await Create("universities", new { name = "University B" });
        var f = await Create("faculties", new { name = "Science", universityId = u });
        var g = await Create("faculties", new { name = "Science", universityId = v });
        var a = await Create("departments", new { name = "Department A", facultyId = f });
        var b = await Create("departments", new { name = "Department B", facultyId = f });
        var c = await Create("departments", new { name = "Department A", facultyId = g });

        Assert.Equal(HttpStatusCode.Conflict, (await client.PostAsJsonAsync(root + "faculties", new { name = " Science ", universityId = u })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync(root + "departments", new { name = "Invalid", facultyId = Guid.NewGuid() })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PutAsJsonAsync(root + $"departments/{a}", new { name = " " })).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await client.PutAsJsonAsync(root + $"departments/{a}", new { name = "Department B" })).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await client.PutAsJsonAsync(root + $"departments/{a}", new { name = "Department Alpha" })).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await client.DeleteAsync(root + $"universities/{u}")).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await client.DeleteAsync(root + $"faculties/{f}")).StatusCode);
        var page = await client.GetFromJsonAsync<OrganizationPage>(root + $"departments?facultyId={f}&search=Department&sort=-name&pageSize=1");
        Assert.Equal(2, page!.Total);
        Assert.Equal(b, Assert.Single(page.Items).Id);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync(root + "departments?pageSize=0")).StatusCode);

        var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        foreach (var (email, department) in new[] { ("a@example.invalid", a), ("b@example.invalid", b) })
        {
            var account = await client.PostAsJsonAsync(root + "accounts", new { email, departmentId = department, role = "Teacher" });
            Assert.Equal(HttpStatusCode.Created, account.StatusCode);
            Assert.True((await users.AddPasswordAsync((await users.FindByEmailAsync(email))!, password)).Succeeded);
        }
        Assert.Equal(HttpStatusCode.Conflict, (await client.DeleteAsync(root + $"departments/{a}")).StatusCode);

        foreach (var (email, own, sibling) in new[] { ("a@example.invalid", a, b), ("b@example.invalid", b, a) })
        {
            await Login(email);
            foreach (var (route, visible, hidden) in new[] { ("departments", own, sibling), ("faculties", f, g), ("universities", u, v) })
            {
                var list = await client.GetFromJsonAsync<OrganizationPage>(root + route);
                Assert.Equal(1, list!.Total);
                Assert.Equal(visible, Assert.Single(list.Items).Id);
                Assert.Equal(HttpStatusCode.OK, (await client.GetAsync(root + $"{route}/{visible}")).StatusCode);
                Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync(root + $"{route}/{hidden}")).StatusCode);
            }
            var foreign = await client.GetFromJsonAsync<OrganizationPage>(root + $"departments?facultyId={g}");
            Assert.Empty(foreign!.Items);
            Assert.Equal(0, foreign.Total);
            Assert.Equal(HttpStatusCode.Forbidden, (await client.PutAsJsonAsync(root + $"departments/{sibling}", new { name = "Changed" })).StatusCode);
            Assert.Equal(HttpStatusCode.Forbidden, (await client.DeleteAsync(root + $"departments/{own}")).StatusCode);
            Assert.Equal(HttpStatusCode.Forbidden, (await client.PostAsJsonAsync(root + "universities", new { name = "New" })).StatusCode);
        }

        await Login(admin);
        foreach (var (route, id) in new[] { ("departments", c), ("faculties", g), ("universities", v) })
        {
            Assert.Equal(HttpStatusCode.NoContent, (await client.DeleteAsync(root + $"{route}/{id}")).StatusCode);
            Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync(root + $"{route}/{id}")).StatusCode);
        }
        Assert.Equal(11, await db.Set<OrganizationAudit>().CountAsync());
        Assert.Equal(1, await db.Set<OrganizationAudit>().CountAsync(item => item.ResourceId == a && item.Action == "Rename"));
    }
}
