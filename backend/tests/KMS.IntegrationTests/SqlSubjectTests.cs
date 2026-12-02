using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using KMS.Api.Auth;
using KMS.Application.Subjects;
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

public sealed class SqlSubjectTests
{
    [SqlServerFact]
    public async Task CatalogScopesSearchAndChangesToTheDepartment()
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
        var services = scope.ServiceProvider;
        var db = services.GetRequiredService<KmsDbContext>();
        await db.Database.MigrateAsync();
        var password = Convert.ToHexString(RandomNumberGenerator.GetBytes(32)) + "a1!";
        const string admin = "admin@example.invalid";
        await services.GetRequiredService<AdminBootstrap>().CreateAsync(admin, password, default);
        var university = new University { Id = Guid.NewGuid(), Name = "U" };
        var faculty = new Faculty { Id = Guid.NewGuid(), UniversityId = university.Id, Name = "F" };
        var a = new Department { Id = Guid.NewGuid(), FacultyId = faculty.Id, Name = "A" };
        var b = new Department { Id = Guid.NewGuid(), FacultyId = faculty.Id, Name = "B" };
        db.AddRange(university, faculty, a, b);
        await db.SaveChangesAsync();
        var users = services.GetRequiredService<UserManager<ApplicationUser>>();
        var adminId = (await users.FindByEmailAsync(admin))!.Id;
        foreach (var (alias, dept, role) in new[] { ("head", a, "DepartmentHead"), ("secretary", b, "DepartmentSecretary"), ("teacher", a, "Teacher") })
        {
            var email = alias + "@example.invalid";
            var result = await services.GetRequiredService<AccountAdministration>().SaveAsync(adminId, null, email, dept.Id, role, true, default);
            Assert.Equal(AccountResult.Saved, result.Result);
            Assert.True((await users.AddPasswordAsync((await users.FindByEmailAsync(email))!, password)).Succeeded);
        }
        const string path = "/api/v1/subjects";
        async Task Login(string alias)
        {
            using var response = await client.PostAsJsonAsync("/api/v1/auth/login", new { email = alias + "@example.invalid", password });
            response.EnsureSuccessStatusCode();
            var token = await response.Content.ReadFromJsonAsync<TokenResponse>();
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token!.AccessToken);
        }
        static CreateSubject Data(Guid department, string code, string name) => new()
        {
            DepartmentId = department, Code = code, Name = name, Credits = 2.75m, IsActive = true
        };
        async Task<Guid> Create(CreateSubject input)
        {
            using var response = await client.PostAsJsonAsync(path, input);
            Assert.Equal(HttpStatusCode.Created, response.StatusCode);
            var id = (await response.Content.ReadFromJsonAsync<Dictionary<string, Guid>>())!["id"];
            Assert.EndsWith($"/subjects/{id}", response.Headers.Location!.ToString());
            return id;
        }
        async Task<SubjectPage> List(string query = "") => (await client.GetFromJsonAsync<SubjectPage>(path + query))!;

        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync(path)).StatusCode);
        await Login("head");
        var local = await Create(Data(a.Id, "CS101", "Data structures"));
        var second = await Create(Data(a.Id, "CS102", "Data models"));
        Assert.Equal(HttpStatusCode.Conflict, (await client.PostAsJsonAsync(path, Data(a.Id, " CS101 ", "Duplicate"))).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.PostAsJsonAsync(path, Data(b.Id, "CS103", "Foreign"))).StatusCode);
        await Login("secretary");
        var foreign = await Create(Data(b.Id, "CS101", "Data structures"));
        Assert.Equal(foreign, Assert.Single((await List("?search=CS101")).Items).Id);
        var edit = new { code = "CS101", name = "Updated", credits = 3.5m, isActive = true };
        Assert.Equal(HttpStatusCode.NotFound, (await client.PutAsJsonAsync($"{path}/{local}", edit)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.DeleteAsync($"{path}/{local}")).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await client.PutAsJsonAsync($"{path}/{foreign}", edit)).StatusCode);

        await Login("teacher");
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync($"{path}/{local}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"{path}/{foreign}")).StatusCode);
        var hidden = await List($"?departmentId={b.Id}&search=CS101");
        Assert.Empty(hidden.Items);
        Assert.Equal(0, hidden.Total);
        var page = await List("?search=Data&isActive=true&sort=code&page=2&pageSize=1");
        Assert.Equal(2, page.Total);
        Assert.Equal(second, Assert.Single(page.Items).Id);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.PutAsJsonAsync($"{path}/{local}", edit)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.PostAsJsonAsync(path, Data(a.Id, "CS103", "New"))).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.DeleteAsync($"{path}/{local}")).StatusCode);

        await Login("admin");
        Assert.Equal(3, (await List()).Total);
        Assert.Equal(3.5m, (await client.GetFromJsonAsync<SubjectInfo>($"{path}/{foreign}"))!.Credits);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync(path + "?pageSize=101")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PutAsJsonAsync($"{path}/{local}",
            new { edit.code, edit.name, credits = 0.001m, edit.isActive })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PutAsJsonAsync($"{path}/{local}",
            new { edit.code, edit.name, edit.credits, edit.isActive, semesterId = Guid.NewGuid() })).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await client.DeleteAsync($"{path}/{local}")).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await client.DeleteAsync($"{path}/{local}")).StatusCode);
        Assert.Equal(local, Assert.Single((await List("?isActive=false")).Items).Id);
        Assert.Equal(2, (await List("?isActive=true")).Total);
        Assert.Equal(1, await db.Set<OrganizationAudit>().CountAsync(x => x.ResourceId == local && x.Action == "Deactivate"));
    }
}
