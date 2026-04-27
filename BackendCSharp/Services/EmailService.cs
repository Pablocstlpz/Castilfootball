using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;

namespace Backend_CSharp.Services;

public class EmailService : IEmailService
{
    private readonly IConfiguration _config;

    public EmailService(IConfiguration config)
    {
        _config = config;
    }

    public async Task SendWelcomeEmailAsync(string toEmail, string nombre, CancellationToken ct = default)
    {
        var host     = _config["EmailSettings:SmtpHost"];
        var portRaw  = _config["EmailSettings:SmtpPort"];
        var user     = _config["EmailSettings:SmtpUser"];
        var password = _config["EmailSettings:SmtpPassword"];
        var fromEmail = _config["EmailSettings:FromEmail"];
        var fromName  = _config["EmailSettings:FromName"];

        if (string.IsNullOrWhiteSpace(host)      ||
            string.IsNullOrWhiteSpace(portRaw)   ||
            string.IsNullOrWhiteSpace(user)      ||
            string.IsNullOrWhiteSpace(password)  ||
            string.IsNullOrWhiteSpace(fromEmail) ||
            string.IsNullOrWhiteSpace(fromName))
        {
            throw new InvalidOperationException(
                "Faltan claves en EmailSettings. Revisa SmtpHost, SmtpPort, SmtpUser, SmtpPassword, FromEmail y FromName.");
        }

        if (!int.TryParse(portRaw, out var port))
        {
            throw new InvalidOperationException("EmailSettings:SmtpPort debe ser un número entero.");
        }

        var message = new MimeMessage();
        message.From.Add(new MailboxAddress(fromName, fromEmail));
        message.To.Add(new MailboxAddress(nombre, toEmail));
        message.Subject = $"¡Bienvenido a CastilFootball, {nombre}!";

        message.Body = new TextPart("html")
        {
            Text = $"""
                    <!DOCTYPE html>
                    <html lang="es">
                    <body style="font-family:Arial,sans-serif;color:#333;max-width:600px;margin:auto;padding:24px;">
                      <h1 style="color:#1a73e8;">¡Hola, {nombre}!</h1>
                      <p>Tu cuenta en <strong>CastilFootball</strong> ha sido creada correctamente.</p>
                      <p>Ya puedes iniciar sesión y empezar a participar en las porras.</p>
                      <p style="margin-top:32px;font-size:12px;color:#888;">Si no has creado esta cuenta, ignora este mensaje.</p>
                    </body>
                    </html>
                    """
        };

        using var client = new SmtpClient();
        await client.ConnectAsync(host, port, SecureSocketOptions.StartTls, ct);
        await client.AuthenticateAsync(user, password, ct);
        await client.SendAsync(message, ct);
        await client.DisconnectAsync(true, ct);
    }

    public async Task SendVerificationEmailAsync(string toEmail, string nombre, string token, CancellationToken ct = default)
    {
        var host      = _config["EmailSettings:SmtpHost"];
        var portRaw   = _config["EmailSettings:SmtpPort"];
        var user      = _config["EmailSettings:SmtpUser"];
        var password  = _config["EmailSettings:SmtpPassword"];
        var fromEmail = _config["EmailSettings:FromEmail"];
        var fromName  = _config["EmailSettings:FromName"];

        if (string.IsNullOrWhiteSpace(host)      ||
            string.IsNullOrWhiteSpace(portRaw)   ||
            string.IsNullOrWhiteSpace(user)      ||
            string.IsNullOrWhiteSpace(password)  ||
            string.IsNullOrWhiteSpace(fromEmail) ||
            string.IsNullOrWhiteSpace(fromName))
        {
            throw new InvalidOperationException(
                "Faltan claves en EmailSettings. Revisa SmtpHost, SmtpPort, SmtpUser, SmtpPassword, FromEmail y FromName.");
        }

        if (!int.TryParse(portRaw, out var port))
        {
            throw new InvalidOperationException("EmailSettings:SmtpPort debe ser un número entero.");
        }

        var baseUrl = _config["AppSettings:BaseUrl"];
        if (string.IsNullOrWhiteSpace(baseUrl))
        {
            throw new InvalidOperationException("AppSettings:BaseUrl no está configurado en el servidor.");
        }

        var verificationLink = $"{baseUrl}/api/usuarios/verificar?token={token}";

        var message = new MimeMessage();
        message.From.Add(new MailboxAddress(fromName, fromEmail));
        message.To.Add(new MailboxAddress(nombre, toEmail));
        message.Subject = $"Verifica tu email en CastilFootball, {nombre}";

        message.Body = new TextPart("html")
        {
            Text = $"""
                    <!DOCTYPE html>
                    <html lang="es">
                    <body style="font-family:Arial,sans-serif;color:#333;max-width:600px;margin:auto;padding:24px;">
                      <h1 style="color:#1a73e8;">¡Hola, {nombre}!</h1>
                      <p>Gracias por registrarte en <strong>CastilFootball</strong>.</p>
                      <p>Para activar tu cuenta, haz clic en el botón:</p>
                      <p style="text-align:center;margin:32px 0;">
                        <a href="{verificationLink}"
                           style="background:#1a73e8;color:#fff;padding:14px 28px;border-radius:6px;text-decoration:none;font-size:16px;font-weight:bold;">
                          Verificar email
                        </a>
                      </p>
                      <p style="font-size:13px;color:#555;">O copia y pega este enlace en tu navegador:<br>{verificationLink}</p>
                      <p style="margin-top:32px;font-size:12px;color:#888;">Si no has creado esta cuenta, ignora este mensaje.</p>
                    </body>
                    </html>
                    """
        };

        using var client = new SmtpClient();
        await client.ConnectAsync(host, port, SecureSocketOptions.StartTls, ct);
        await client.AuthenticateAsync(user, password, ct);
        await client.SendAsync(message, ct);
        await client.DisconnectAsync(true, ct);
    }
}
