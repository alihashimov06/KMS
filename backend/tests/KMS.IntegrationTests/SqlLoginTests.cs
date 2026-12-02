using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using KMS.Api.Auth;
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

public sealed class SqlServerFactAttribute : FactAttribute
{
    public SqlServerFactAttribute()
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("KMS_TEST_SQL")))
            Skip = "Set KMS_TEST_SQL to a SQL Server connection with create-database permission.";
    }
}

public sealed class SqlLoginTests
{
    [SqlServerFact]
    public async Task FreshDatabaseSupportsBootstrapLoginAndDeactivation()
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
        using var client = factory.CreateClient(new() { BaseAddress = new Uri("https://localhost") });
        using var scope = factory.Services.CreateScope();
        var services = scope.ServiceProvider;
        var db = services.GetRequiredService<KmsDbContext>();
        await db.Database.MigrateAsync();
        var email = "admin@example.invalid";
        var password = Convert.ToHexString(RandomNumberGenerator.GetBytes(32)) + "aA1!";
        var bootstrap = services.GetRequiredService<AdminBootstrap>();
        await bootstrap.CreateAsync(email, password, default);
        await Assert.ThrowsAsync<InvalidOperationException>(() => bootstrap.CreateAsync(email, password, default));
        Assert.Equal("Healthy", await client.GetStringAsync("/health/ready"));
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.PostAsJsonAsync("/api/v1/auth/login",
            new { email, password = "incorrect" })).StatusCode);
        var login = await client.PostAsJsonAsync("/api/v1/auth/login", new { email, password });
        login.EnsureSuccessStatusCode();
        var token = await login.Content.ReadFromJsonAsync<TokenResponse>();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token!.AccessToken);
        var profile = await client.GetFromJsonAsync<ProfileResponse>("/api/v1/auth/me");
        Assert.Equal(email, profile!.UserName);
        Assert.Contains("SuperAdmin", profile.Roles);
        using var administration = factory.Services.CreateScope();
        var userManager = administration.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var user = (await userManager.FindByEmailAsync(email))!;
        Assert.True((await userManager.RemoveFromRoleAsync(user, "SuperAdmin")).Succeeded);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync("/api/v1/auth/me")).StatusCode);
        user.IsActive = false;
        Assert.True((await userManager.UpdateAsync(user)).Succeeded);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/v1/auth/me")).StatusCode);
    }
}
