using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using KMS.Api.Auth;
using KMS.Application.Teachers;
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

public sealed class SqlTeacherTests
{
    [SqlServerFact]
    public async Task ProfilesAndSearchRespectDepartmentAndAccountOwnership()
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
        const string admin = "admin@example.invalid";
        var password = Convert.ToHexString(RandomNumberGenerator.GetBytes(32)) + "a1!";
        await services.GetRequiredService<AdminBootstrap>().CreateAsync(admin, password, default);
        var u = new University { Id = Guid.NewGuid(), Name = "University" };
        var f = new Faculty { Id = Guid.NewGuid(), UniversityId = u.Id, Name = "Faculty" };
        var a = new Department { Id = Guid.NewGuid(), FacultyId = f.Id, Name = "A" };
        var b = new Department { Id = Guid.NewGuid(), FacultyId = f.Id, Name = "B" };
        db.AddRange(u, f, a, b);
        await db.SaveChangesAsync();
        var users = services.GetRequiredService<UserManager<ApplicationUser>>();
        var accounts = services.GetRequiredService<AccountAdministration>();
        var adminId = (await users.FindByEmailAsync(admin))!.Id;
        async Task<Guid> Account(string alias, Department dept, string role)
        {
            var email = alias + "@example.invalid";
            var result = await accounts.SaveAsync(adminId, null, email, dept.Id, role, true, default);
            Assert.Equal(AccountResult.Saved, result.Result);
            Assert.True((await users.AddPasswordAsync((await users.FindByEmailAsync(email))!, password)).Succeeded);
            return result.Id!.Value;
        }

        var owner = await Account("owner", a, "Teacher");
        await Account("secretary", a, "DepartmentSecretary");
        var head = await Account("head", b, "DepartmentHead");
        async Task Login(string alias)
        {
            using var response = await client.PostAsJsonAsync("/api/v1/auth/login",
                new { email = alias + "@example.invalid", password });
            response.EnsureSuccessStatusCode();
            var token = await response.Content.ReadFromJsonAsync<TokenResponse>();
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token!.AccessToken);
        }

        const string path = "/api/v1/teachers";
        static CreateTeacher Data(Guid department, string last, string status = "Active") => new()
        {
            DepartmentId = department, FirstName = "Leyla", LastName = last, Position = "Lecturer",
            Email = last + "@example.invalid", EmploymentStatus = status
        };
        async Task<Guid> Create(CreateTeacher request)
        {
            using var response = await client.PostAsJsonAsync(path, request);
            Assert.Equal(HttpStatusCode.Created, response.StatusCode);
            var id = (await response.Content.ReadFromJsonAsync<Dictionary<string, Guid>>())!["id"];
            Assert.EndsWith($"/teachers/{id}", response.Headers.Location!.ToString());
            return id;
        }

        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync(path)).StatusCode);
        await Login("admin");
        var own = await Create(Data(a.Id, "Alpha"));
        var colleague = await Create(Data(a.Id, "Beta", "Inactive"));
        var foreign = await Create(Data(b.Id, "Alpha"));
        Assert.Equal(HttpStatusCode.Conflict, (await client.PostAsJsonAsync(path, Data(a.Id, "Alpha"))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PutAsJsonAsync($"{path}/{own}/account", new { applicationUserId = head })).StatusCode);
        await Login("owner");
        Assert.Equal(0, (await client.GetFromJsonAsync<TeacherPage>(path))!.Total);
        await Login("admin");
        Assert.Equal(HttpStatusCode.NoContent, (await client.PutAsJsonAsync($"{path}/{own}/account", new { applicationUserId = owner })).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await client.PutAsJsonAsync($"{path}/{colleague}/account", new { applicationUserId = owner })).StatusCode);

        await Login("owner");
        var ownList = await client.GetFromJsonAsync<TeacherPage>(path);
        Assert.Equal(own, Assert.Single(ownList!.Items).Id);
        foreach (var hidden in new[] { colleague, foreign })
        {
            Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"{path}/{hidden}")).StatusCode);
            Assert.Equal(HttpStatusCode.NotFound, (await client.PutAsJsonAsync($"{path}/{hidden}/contact", new { phoneNumber = "+994501234567" })).StatusCode);
        }
        Assert.Equal(HttpStatusCode.NoContent, (await client.PutAsJsonAsync($"{path}/{own}/contact", new { phoneNumber = "+994501234567" })).StatusCode);
        Assert.Equal("+994501234567", (await client.GetFromJsonAsync<TeacherProfile>($"{path}/{own}"))!.PhoneNumber);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.PostAsJsonAsync(path, Data(a.Id, "Gamma"))).StatusCode);

        var edit = new { firstName = "Leyla", lastName = "Beta", email = "Beta@example.invalid",
            employmentStatus = "Active", position = "Senior Lecturer" };
        await Login("secretary");
        var second = await client.GetFromJsonAsync<TeacherPage>(path + "?search=Leyla&position=Lecturer&pageSize=1&page=2");
        Assert.Equal(2, second!.Total);
        Assert.Equal(colleague, Assert.Single(second.Items).Id);
        var inactive = await client.GetFromJsonAsync<TeacherPage>(path + "?employmentStatus=Inactive");
        Assert.Equal(colleague, Assert.Single(inactive!.Items).Id);
        var sorted = await client.GetFromJsonAsync<TeacherPage>(path + "?sort=-name&pageSize=1");
        Assert.Equal(colleague, Assert.Single(sorted!.Items).Id);
        var hiddenPage = await client.GetFromJsonAsync<TeacherPage>($"{path}?departmentId={b.Id}&search=Alpha");
        Assert.Empty(hiddenPage!.Items);
        Assert.Equal(0, hiddenPage.Total);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"{path}/{foreign}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.PutAsJsonAsync($"{path}/{foreign}", edit)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.PostAsJsonAsync(path, Data(b.Id, "Gamma"))).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.PutAsJsonAsync($"{path}/{colleague}/account", new { applicationUserId = owner })).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await client.PutAsJsonAsync($"{path}/{colleague}", edit)).StatusCode);
        Assert.Equal("Senior Lecturer", (await client.GetFromJsonAsync<TeacherProfile>($"{path}/{colleague}"))!.Position);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync(path + "?pageSize=101")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync(path, Data(a.Id, "Gamma", "Unknown"))).StatusCode);
        await Login("head");
        Assert.Equal(foreign, Assert.Single((await client.GetFromJsonAsync<TeacherPage>(path))!.Items).Id);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"{path}/{own}")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.PutAsJsonAsync($"{path}/{foreign}", edit)).StatusCode);
    }
}
