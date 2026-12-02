using System.Security.Claims;
using System.Threading.RateLimiting;
using KMS.Api.Auth;
using KMS.Application.Identity;
using KMS.Infrastructure.Identity;
using KMS.Infrastructure.Organization;
using KMS.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.IdentityModel.Tokens;
using Serilog;

var builder = WebApplication.CreateBuilder(args);
QuestPDF.Settings.License = builder.Configuration.GetValue("Reports:QuestPdfLicense", QuestPDF.Infrastructure.LicenseType.Community);
builder.Services.AddSerilog(log => log.MinimumLevel.Information()
    .MinimumLevel.Override("Microsoft", Serilog.Events.LogEventLevel.Warning)
    .WriteTo.Console());
var connection = builder.Configuration.GetConnectionString("Kms")
    ?? throw new InvalidOperationException("Configure ConnectionStrings:Kms.");
builder.Services.AddDbContext<KmsDbContext>(o => o.UseSqlServer(connection));
builder.Services.AddIdentityCore<ApplicationUser>(o =>
{
    o.User.RequireUniqueEmail = true;
    o.Password.RequiredLength = 12;
    o.Lockout.MaxFailedAccessAttempts = 5;
}).AddRoles<IdentityRole<Guid>>().AddEntityFrameworkStores<KmsDbContext>().AddSignInManager()
    .AddDefaultTokenProviders();
builder.Services.Configure<DataProtectionTokenProviderOptions>(o => o.TokenLifespan = TimeSpan.FromMinutes(15));
builder.Services.AddScoped<PasswordUpdates>();
builder.Services.AddScoped<AccountAdministration>();
builder.Services.AddScoped<OrganizationDirectory>();
builder.Services.AddScoped<OrganizationChanges>();
builder.Services.AddScoped<KMS.Infrastructure.Subjects.SubjectCatalog>();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<KMS.Infrastructure.Academic.AcademicCalendar>();
builder.Services.AddScoped<KMS.Infrastructure.Academic.SemesterAssignments>();
builder.Services.AddScoped<KMS.Infrastructure.WorkPlans.WorkPlanService>();
builder.Services.AddScoped<KMS.Infrastructure.Meetings.MeetingService>();
builder.Services.AddScoped<KMS.Infrastructure.Tasks.DepartmentTasks>();
builder.Services.AddScoped<KMS.Infrastructure.Research.ScientificActivities>();
builder.Services.AddScoped<KMS.Infrastructure.Documents.DocumentRegistry>();
builder.Services.AddScoped<KMS.Infrastructure.Notifications.NotificationInbox>();
builder.Services.AddScoped<KMS.Infrastructure.Reports.DepartmentReports>();
builder.Services.AddScoped<KMS.Infrastructure.Dashboard.DepartmentDashboard>();
builder.Services.AddScoped<KMS.Infrastructure.Teachers.TeacherProfiles>();
builder.Services.AddSingleton<IRecoveryMail, SmtpRecoveryMail>();
builder.Services.AddSingleton<RecoveryDelivery>();
builder.Services.AddHostedService(sp => sp.GetRequiredService<RecoveryDelivery>());
builder.Services.AddScoped<AdminBootstrap>();

var encodedKey = builder.Configuration["Jwt:SigningKey"]
    ?? throw new InvalidOperationException("Configure Jwt:SigningKey with at least 32 random bytes in Base64.");
var key = new SymmetricSecurityKey(Convert.FromBase64String(encodedKey));
if (key.KeySize < 256) throw new InvalidOperationException("Signing key is too short.");
builder.Services.AddSingleton(key);
builder.Services.AddScoped<AccessTokens>();
builder.Services.AddScoped<PasswordLogin>();
builder.Services.AddScoped<RefreshSessions>();
if (builder.Configuration.GetValue<bool>("Sessions:EnableCleanup"))
    builder.Services.AddHostedService<ExpiredSessionCleanup>();
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(options =>
{
    options.MapInboundClaims = false;
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true, ValidIssuer = builder.Configuration["Jwt:Issuer"],
        ValidateAudience = true, ValidAudience = builder.Configuration["Jwt:Audience"],
        ValidateLifetime = true, ValidateIssuerSigningKey = true, IssuerSigningKey = key,
        ValidAlgorithms = [SecurityAlgorithms.HmacSha256], ClockSkew = TimeSpan.FromSeconds(10)
    };
    options.Events = new JwtBearerEvents
    {
        OnTokenValidated = async context =>
        {
            var services = context.HttpContext.RequestServices;
            var users = services.GetRequiredService<UserManager<ApplicationUser>>();
            var user = await users.GetUserAsync(context.Principal!);
            if (user is null || !AccountAccess.CanSignIn(user.IsActive, await users.IsLockedOutAsync(user))
                || AccessTokens.SessionVersion(user) != context.Principal!.FindFirstValue("session_version"))
            {
                context.Fail("Session expired.");
                return;
            }
            var db = services.GetRequiredService<KmsDbContext>();
            if (!Guid.TryParse(context.Principal!.FindFirstValue("sid"), out var sessionId) ||
                !await db.RefreshSessions.AnyAsync(s => s.Id == sessionId && s.UserId == user.Id &&
                    s.RevokedAt == null && s.ExpiresAt > DateTimeOffset.UtcNow, context.HttpContext.RequestAborted))
            {
                context.Fail("Session expired.");
                return;
            }
            var factory = services.GetRequiredService<IUserClaimsPrincipalFactory<ApplicationUser>>();
            context.Principal = await factory.CreateAsync(user);
        }
    };
});
builder.Services.AddAuthorization(o =>
{
    o.FallbackPolicy = new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build();
    o.AddPolicy(AccountAccess.ProfileRead, p => p.RequireAuthenticatedUser()
        .RequireClaim(AccountAccess.PermissionClaim, AccountAccess.ProfileRead));
});
builder.Services.AddRateLimiter(o =>
{
    o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    o.AddPolicy("password", ctx => RateLimitPartition.GetFixedWindowLimiter(
        ctx.Connection.RemoteIpAddress?.ToString() ?? "local",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 10, Window = TimeSpan.FromMinutes(1) }));
    o.AddPolicy("session", ctx => RateLimitPartition.GetFixedWindowLimiter(
        ctx.Connection.RemoteIpAddress?.ToString() ?? "local",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 60, Window = TimeSpan.FromMinutes(1) }));
    o.AddPolicy("login", ctx => RateLimitPartition.GetFixedWindowLimiter(
        ctx.Connection.RemoteIpAddress?.ToString() ?? "local",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 10, Window = TimeSpan.FromMinutes(1) }));
});
builder.Services.AddControllers();
builder.Services.AddProblemDetails();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddHealthChecks().AddCheck<DatabaseReadiness>("database", tags: ["ready"]);

var app = builder.Build();
if (args.Contains("--bootstrap-admin"))
{
    using var scope = app.Services.CreateScope();
    var email = Environment.GetEnvironmentVariable("KMS_BOOTSTRAP_EMAIL");
    var password = Environment.GetEnvironmentVariable("KMS_BOOTSTRAP_PASSWORD");
    if (string.IsNullOrWhiteSpace(email) || string.IsNullOrEmpty(password))
        throw new InvalidOperationException("Set the bootstrap email and password in the process environment.");
    await scope.ServiceProvider.GetRequiredService<AdminBootstrap>().CreateAsync(email, password, CancellationToken.None);
    return;
}
app.UseExceptionHandler();
app.UseStatusCodePages();
if (!app.Environment.IsDevelopment()) app.UseHsts();
app.UseHttpsRedirection();
app.Use(async (ctx, next) =>
{
    if (!ctx.Request.IsHttps)
    {
        ctx.Response.StatusCode = StatusCodes.Status400BadRequest;
        return;
    }
    await next();
});
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}
if (app.Environment.IsDevelopment() && app.Configuration.GetValue<bool>("LocalPreview"))
{
    var dist = Path.GetFullPath("../../../frontend/dist", app.Environment.ContentRootPath);
    var index = Path.Combine(dist, "index.html");
    if (!File.Exists(index)) throw new InvalidOperationException("Build the React frontend before starting the local preview.");
    var files = new Microsoft.Extensions.FileProviders.PhysicalFileProvider(dist);
    app.Lifetime.ApplicationStopped.Register(files.Dispose);
    app.UseStaticFiles(new StaticFileOptions { FileProvider = files });
    app.MapFallback(async context =>
    {
        if (context.Request.Path.StartsWithSegments("/api") || context.Request.Path.StartsWithSegments("/health"))
        {
            context.Response.StatusCode = StatusCodes.Status404NotFound;
            return;
        }
        context.Response.ContentType = "text/html; charset=utf-8";
        await context.Response.SendFileAsync(index);
    }).AllowAnonymous();
}
app.UseRouting();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = _ => false }).AllowAnonymous();
app.MapHealthChecks("/health/ready", new HealthCheckOptions { Predicate = r => r.Tags.Contains("ready") }).AllowAnonymous();
app.Run();

public sealed class DatabaseReadiness(KmsDbContext db) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken)
    {
        await db.Users.Select(u => u.Id).Take(1).ToArrayAsync(cancellationToken);
        return HealthCheckResult.Healthy();
    }
}

public partial class Program { }

