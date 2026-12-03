
using System.Net;
using System.Net.Mail;
using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.Extensions.Logging;

namespace LibraryManagementSystem.Services
{
    public class EmailService : IEmailService, IEmailSender
    {
        private readonly IConfiguration _config;
        private readonly ILogger<EmailService> _logger;

        public EmailService(IConfiguration config, ILogger<EmailService> logger)
        {
            _config = config;
            _logger = logger;
        }

        public async Task SendEmailAsync(string toEmail, string subject, string message)
        {
            var smtpServer = _config["EmailSettings:SmtpServer"];
            var senderEmail = _config["EmailSettings:SenderEmail"];
            var username = _config["EmailSettings:Username"];
            var password = _config["EmailSettings:Password"];
            if (string.IsNullOrWhiteSpace(smtpServer) ||
                string.IsNullOrWhiteSpace(senderEmail) ||
                string.IsNullOrWhiteSpace(username) ||
                string.IsNullOrWhiteSpace(password) ||
                senderEmail.Contains("YOUR_", StringComparison.OrdinalIgnoreCase) ||
                username.Contains("YOUR_", StringComparison.OrdinalIgnoreCase) ||
                password.Contains("YOUR_", StringComparison.OrdinalIgnoreCase) ||
                !int.TryParse(_config["EmailSettings:Port"], out var port))
            {
                _logger.LogWarning("Email delivery was skipped because EmailSettings are incomplete. Configure SMTP settings to enable email notifications.");
                return;
            }

            using var smtpClient = new SmtpClient(smtpServer)
            {
                Port = port,
                Credentials = new NetworkCredential(username, password),
                EnableSsl = true
            };

            using var mailMessage = new MailMessage
            {
                From = new MailAddress(senderEmail, _config["EmailSettings:SenderName"] ?? "GEN-Z Library"),
                Subject = subject,
                Body = message,
                IsBodyHtml = true
            };

            mailMessage.To.Add(toEmail);
            await smtpClient.SendMailAsync(mailMessage);
        }
    }
}
