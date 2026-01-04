using System.Net;
using System.Net.Mail;
using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace ModeMen.Infrastructure.Services;

public class EmailSender : IEmailSender
{
    private readonly IConfiguration _configuration;
    private readonly ILogger<EmailSender> _logger;

    public EmailSender(IConfiguration configuration, ILogger<EmailSender> logger)
    {
        _configuration = configuration;
        _logger = logger;
    }

    public async Task SendEmailAsync(string email, string subject, string htmlMessage)
    {
        var smtpServer = _configuration["EmailSettings:Server"];
        var smtpPort = int.TryParse(_configuration["EmailSettings:Port"], out var port) ? port : 587;
        var smtpUsername = _configuration["EmailSettings:Username"];
        var smtpPassword = _configuration["EmailSettings:Password"];
        var senderEmail = _configuration["EmailSettings:SenderEmail"] ?? "no-reply@modemen.com";

        if (string.IsNullOrEmpty(smtpServer) || string.IsNullOrEmpty(smtpUsername) || string.IsNullOrEmpty(smtpPassword))
        {
            _logger.LogInformation("SMTP not configured. Mocking email send.");
            _logger.LogInformation($"To: {email}");
            _logger.LogInformation($"Subject: {subject}");
            _logger.LogInformation($"Body: {htmlMessage}");
            return;
        }

        try
        {
            using var client = new SmtpClient(smtpServer, smtpPort);
            client.EnableSsl = true;
            client.Credentials = new NetworkCredential(smtpUsername, smtpPassword);

            var mailMessage = new MailMessage
            {
                From = new MailAddress(senderEmail, "ModeMen"),
                Subject = subject,
                Body = htmlMessage,
                IsBodyHtml = true
            };
            mailMessage.To.Add(email);

            await client.SendMailAsync(mailMessage);
            _logger.LogInformation($"Email sent to {email} successfully via SMTP.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, $"Error sending email to {email}.");
            throw;
        }
    }
}
