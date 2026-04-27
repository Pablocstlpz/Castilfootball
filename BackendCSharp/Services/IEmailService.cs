namespace Backend_CSharp.Services;

public interface IEmailService
{
    Task SendWelcomeEmailAsync(string toEmail, string nombre, CancellationToken ct = default);
    Task SendVerificationEmailAsync(string toEmail, string nombre, string token, CancellationToken ct = default);
}
