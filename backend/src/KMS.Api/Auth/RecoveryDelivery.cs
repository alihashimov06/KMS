using System.Net;
using System.Net.Mail;
using System.Threading.Channels;
using KMS.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;

namespace KMS.Api.Auth;

public interface IRecoveryMail
{
    bool IsConfigured { get; }
    Task SendAsync(string email, string token, CancellationToken ct);
}

internal sealed class SmtpRecoveryMail(IConfiguration config) : IRecoveryMail
{
    public bool IsConfigured => !string.IsNullOrWhiteSpace(config["Recovery:SmtpHost"])
        && MailAddress.TryCreate(config["Recovery:From"], out _);

    public async Task SendAsync(string email, string token, CancellationToken ct)
    {
        using var smtp = new SmtpClient(config["Recovery:SmtpHost"], config.GetValue("Recovery:Port", 587))
        {
            EnableSsl = true,
            DeliveryMethod = SmtpDeliveryMethod.Network
        };
        var user = config["Recovery:User"];
        if (!string.IsNullOrWhiteSpace(user))
            smtp.Credentials = new NetworkCredential(user, config["Recovery:Password"]);
        using var message = new MailMessage(config["Recovery:From"]!, email)
        {
            Subject = "KMS parolunun bərpası",
            Body = $"Parolunuzu bərpa etmək üçün aşağıdakı kodu istifadə edin. Kod 15 dəqiqə qüvvədədir.\n\n{token}\n\nBərpa istəməmisinizsə, bu məktubu nəzərə almayın."
        };
        await smtp.SendMailAsync(message, ct);
    }
}

public sealed class RecoveryDelivery(IServiceScopeFactory scopes, IRecoveryMail mail, ILogger<RecoveryDelivery> logger)
    : BackgroundService
{
    private readonly Channel<string> requests = Channel.CreateBounded<string>(128);

    public bool TryQueue(string email) => mail.IsConfigured && requests.Writer.TryWrite(email);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await foreach (var email in requests.Reader.ReadAllAsync(stoppingToken))
        {
            try
            {
                using var scope = scopes.CreateScope();
                var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
                var user = await users.FindByEmailAsync(email);
                if (user is not { IsActive: true, Email: not null }) continue;
                var token = await users.GeneratePasswordResetTokenAsync(user);
                using var deadline = CancellationTokenSource.CreateLinkedTokenSource(stoppingToken);
                deadline.CancelAfter(TimeSpan.FromSeconds(20));
                await mail.SendAsync(user.Email, token, deadline.Token);
            }
            catch (Exception) when (!stoppingToken.IsCancellationRequested)
            {
                logger.LogWarning("Password recovery delivery failed.");
            }
        }
    }
}
