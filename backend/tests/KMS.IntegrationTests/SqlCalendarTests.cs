using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using KMS.Api.Auth;
using KMS.Application.Academic;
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

public sealed class SqlCalendarTests
{
    private sealed class CalendarClock : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = new(2030, 9, 1, 12, 0, 0, TimeSpan.Zero);
        public override DateTimeOffset GetUtcNow() => Now;
    }

    [SqlServerFact]
    public async Task SemesterBelongsToItsYearAndHistorySurvivesRolloverAndClosure()
    {
        var clock = new CalendarClock();
        var connection = new SqlConnectionStringBuilder(Environment.GetEnvironmentVariable("KMS_TEST_SQL"))
        {
            InitialCatalog = $"KmsTest_{Guid.NewGuid():N}"
        };
        using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Development");
            builder.UseSetting("ConnectionStrings:Kms", connection.ConnectionString);
            builder.UseSetting("Jwt:SigningKey", Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)));
            builder.ConfigureServices(services => services.AddSingleton<TimeProvider>(clock));
        });
        using var client = factory.CreateClient(new() { BaseAddress = new Uri("https://localhost") });
        using var scope = factory.Services.CreateScope();
        var services = scope.ServiceProvider;
        var db = services.GetRequiredService<KmsDbContext>();
        await db.Database.MigrateAsync();
        var password = Convert.ToHexString(RandomNumberGenerator.GetBytes(32)) + "a1!";
        const string admin = "admin@example.invalid";
        await services.GetRequiredService<AdminBootstrap>().CreateAsync(admin, password, default);
        var university = new University { Id = Guid.NewGuid(), Name = "A" };
        var other = new University { Id = Guid.NewGuid(), Name = "B" };
        var faculty = new Faculty { Id = Guid.NewGuid(), UniversityId = university.Id, Name = "Faculty" };
        var department = new Department { Id = Guid.NewGuid(), FacultyId = faculty.Id, Name = "Department" };
        db.AddRange(university, other, faculty, department);
        await db.SaveChangesAsync();
        const string staff = "staff@example.invalid";
        var users = services.GetRequiredService<UserManager<ApplicationUser>>();
        Assert.True((await users.CreateAsync(new ApplicationUser { Email = staff, UserName = staff, DepartmentId = department.Id }, password)).Succeeded);

        async Task Login(string email)
        {
            using var response = await client.PostAsJsonAsync("/api/v1/auth/login", new { email, password });
            response.EnsureSuccessStatusCode();
            var token = await response.Content.ReadFromJsonAsync<TokenResponse>();
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token!.AccessToken);
        }

        async Task<Guid> Create(string path, object body)
        {
            using var response = await client.PostAsJsonAsync(path, body);
            Assert.Equal(HttpStatusCode.Created, response.StatusCode);
            var id = (await response.Content.ReadFromJsonAsync<Dictionary<string, Guid>>())!["id"];
            Assert.EndsWith($"/{id}", response.Headers.Location!.ToString());
            return id;
        }

        const string root = "/api/v1/academic-years";
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync(root)).StatusCode);
        await Login(admin);
        var first = new { universityId = university.Id, name = "2030–2031", startsOn = "2030-09-01", endsOn = "2031-08-31" };
        var y = await Create(root, first);
        Assert.Equal(HttpStatusCode.Conflict, (await client.PostAsJsonAsync(root, first)).StatusCode);
        var foreign = await Create(root, new { universityId = other.Id, first.name, first.startsOn, first.endsOn });
        var next = await Create(root, new { universityId = university.Id, name = "2031–2032", startsOn = "2031-09-01", endsOn = "2032-08-31" });
        var semesters = $"{root}/{y}/semesters";
        var term = new { name = "Payız", startsOn = first.startsOn, endsOn = "2031-01-31" };
        var id = await Create(semesters, term);
        var original = await client.GetFromJsonAsync<SemesterInfo>($"{semesters}/{id}");
        Assert.Equal(y, original!.AcademicYearId);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"{root}/{next}/semesters/{id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.PutAsJsonAsync($"{root}/{next}/semesters/{id}", term)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.PostAsJsonAsync($"{root}/{Guid.NewGuid()}/semesters", term)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await client.PostAsJsonAsync(semesters, term)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync(semesters, new { name = "Invalid", startsOn = first.startsOn, endsOn = "2031-09-01" })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PutAsJsonAsync($"{root}/{y}", new { first.name, startsOn = "2030-09-02", first.endsOn })).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await client.DeleteAsync($"/api/v1/universities/{university.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.MethodNotAllowed, (await client.DeleteAsync($"{root}/{y}")).StatusCode);

        await Login(staff);
        var visible = await client.GetFromJsonAsync<CalendarPage<AcademicYearInfo>>(root);
        Assert.Equal(2, visible!.Total);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync($"{semesters}/{id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"{root}/{foreign}/semesters")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.PostAsync($"{root}/{y}/close", null)).StatusCode);
        await Login(admin);

        clock.Now = new(2031, 8, 31, 19, 59, 59, TimeSpan.Zero);
        Assert.False((await client.GetFromJsonAsync<AcademicYearInfo>($"{root}/{y}"))!.IsReadOnly);
        clock.Now = clock.Now.AddSeconds(1);
        var historical = await client.GetFromJsonAsync<AcademicYearInfo>($"{root}/{y}");
        Assert.True(historical!.IsReadOnly);
        Assert.Null(historical.ClosedAt);
        var change = new { name = "Changed", first.startsOn, endsOn = "2032-08-31" };
        Assert.Equal(HttpStatusCode.Conflict, (await client.PutAsJsonAsync($"{root}/{y}", change)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await client.PutAsJsonAsync($"{semesters}/{id}", term)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await client.PostAsJsonAsync(semesters, term)).StatusCode);
        var newTerm = new { name = "Payız", startsOn = "2031-09-01", endsOn = "2032-01-31" };
        var nextTerm = await Create($"{root}/{next}/semesters", newTerm);
        Assert.Equal(HttpStatusCode.NoContent, (await client.PostAsync($"{root}/{next}/close", null)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await client.PostAsync($"{root}/{next}/close", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await client.PutAsJsonAsync($"{root}/{next}/semesters/{nextTerm}", newTerm)).StatusCode);
        var closed = await client.GetFromJsonAsync<AcademicYearInfo>($"{root}/{next}");
        Assert.True(closed!.IsReadOnly);
        Assert.NotNull(closed.ClosedAt);
        Assert.Equal(historical, await client.GetFromJsonAsync<AcademicYearInfo>($"{root}/{y}"));
        Assert.Equal(original, Assert.Single((await client.GetFromJsonAsync<CalendarPage<SemesterInfo>>(semesters))!.Items));
    }
}
