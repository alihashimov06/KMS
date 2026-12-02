using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using KMS.Api.Auth;
using KMS.Infrastructure.Identity;
using KMS.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Net.Http.Headers;
using Xunit;

namespace KMS.IntegrationTests;

public sealed class SqlSessionTests
{
    [SqlServerFact]
    public async Task RotationReplayAndLogoutAreScopedToOneLogin()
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
        var email = "session@example.invalid";
        var password = Convert.ToHexString(RandomNumberGenerator.GetBytes(32)) + "aA1!";
        await scope.ServiceProvider.GetRequiredService<AdminBootstrap>().CreateAsync(email, password, default);

        async Task<BrowserSession> Login() =>
            await ReadSession(await client.PostAsJsonAsync("/api/v1/auth/login", new { email, password }));

        var first = await Login();
        var other = await Login();
        foreach (var action in new[] { "refresh", "logout" })
        {
            using var denied = await Send(client, action, first.Cookie, csrf: false);
            Assert.Equal(HttpStatusCode.Forbidden, denied.StatusCode);
            Assert.False(denied.Headers.Contains("Set-Cookie"));
        }

        var rotated = await ReadSession(await Send(client, "refresh", first.Cookie));
        Assert.NotEqual(first.Cookie, rotated.Cookie);
        Assert.Equal(first.Expires, rotated.Expires);
        Assert.Equal(HttpStatusCode.OK, await Profile(client, rotated.Access));
        Assert.Equal(HttpStatusCode.Unauthorized, (await Send(client, "refresh", first.Cookie)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await Send(client, "refresh", rotated.Cookie)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, await Profile(client, rotated.Access));
        Assert.Equal(HttpStatusCode.OK, await Profile(client, other.Access));

        using var logout = await Send(client, "logout", other.Cookie);
        Assert.Equal(HttpStatusCode.NoContent, logout.StatusCode);
        Assert.True(SetCookieHeaderValue.Parse(logout.Headers.GetValues("Set-Cookie").Single()).Expires < DateTimeOffset.UtcNow);
        Assert.Equal(HttpStatusCode.NoContent, (await Send(client, "logout", other.Cookie)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, await Profile(client, other.Access));
        Assert.Equal(HttpStatusCode.Unauthorized, (await Send(client, "refresh", other.Cookie)).StatusCode);

        var concurrent = await Login();
        var attempts = await Task.WhenAll(Send(client, "refresh", concurrent.Cookie), Send(client, "refresh", concurrent.Cookie));
        var winner = await ReadSession(Assert.Single(attempts, r => r.IsSuccessStatusCode));
        Assert.Single(attempts, r => r.StatusCode == HttpStatusCode.Unauthorized);
        Assert.Equal(HttpStatusCode.Unauthorized, (await Send(client, "refresh", winner.Cookie)).StatusCode);

        var expired = await Login();
        await db.RefreshSessions.Where(s => s.RevokedAt == null)
            .ExecuteUpdateAsync(set => set.SetProperty(s => s.ExpiresAt, DateTimeOffset.UtcNow.AddSeconds(-1)));
        Assert.Equal(HttpStatusCode.Unauthorized, (await Send(client, "refresh", expired.Cookie)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, await Profile(client, expired.Access));
        var now = DateTimeOffset.UtcNow;
        var active = await Login();
        var expiredId = await db.RefreshSessions.Where(s => s.RevokedAt == null && s.ExpiresAt < now)
            .Select(s => s.Id).SingleAsync();
        await db.RefreshSessions.Where(s => s.Id == expiredId)
            .ExecuteUpdateAsync(set => set.SetProperty(s => s.ExpiresAt, now.AddDays(-30)));
        var before = await db.RefreshSessions.CountAsync();
        Assert.Equal(1, await ExpiredSessionCleanup.DeleteExpiredAsync(db, now, default));
        Assert.Equal(before - 1, await db.RefreshSessions.CountAsync());
        Assert.False(await db.RefreshCredentials.AnyAsync(c => c.SessionId == expiredId));
        Assert.Equal(0, await ExpiredSessionCleanup.DeleteExpiredAsync(db, now, default));
        Assert.Equal(HttpStatusCode.Unauthorized, (await Send(client, "refresh", expired.Cookie)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, await Profile(client, active.Access));
    }

    private sealed record BrowserSession(string Cookie, string Access, DateTimeOffset Expires);

    private static async Task<BrowserSession> ReadSession(HttpResponseMessage response)
    {
        using (response)
        {
            response.EnsureSuccessStatusCode();
            var cookie = SetCookieHeaderValue.Parse(response.Headers.GetValues("Set-Cookie").Single());
            Assert.Equal("__Host-KmsRefresh", cookie.Name.Value);
            Assert.True(cookie.HttpOnly && cookie.Secure);
            Assert.Equal(Microsoft.Net.Http.Headers.SameSiteMode.Strict, cookie.SameSite);
            Assert.False(cookie.Domain.HasValue);
            Assert.Equal("/", cookie.Path.Value);
            var json = await response.Content.ReadAsStringAsync();
            Assert.DoesNotContain(cookie.Value.Value!, json);
            var token = await response.Content.ReadFromJsonAsync<TokenResponse>();
            return new($"{cookie.Name}={cookie.Value}", token!.AccessToken, cookie.Expires!.Value);
        }
    }

    private static async Task<HttpResponseMessage> Send(HttpClient client, string action, string cookie, bool csrf = true)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/auth/{action}");
        request.Headers.Add("Cookie", cookie);
        if (csrf) request.Headers.Add("X-KMS-CSRF", "1");
        return await client.SendAsync(request);
    }

    private static async Task<HttpStatusCode> Profile(HttpClient client, string access)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/auth/me");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", access);
        using var response = await client.SendAsync(request);
        return response.StatusCode;
    }
}
