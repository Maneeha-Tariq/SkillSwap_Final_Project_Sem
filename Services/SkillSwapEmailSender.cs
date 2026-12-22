using System.Net;
using System.Net.Mail;
using Microsoft.AspNetCore.Identity.UI.Services;

namespace SkillSwap_Second_delieverable.Services
{
    // Sends real email when the "Smtp" section is configured (Host, Port, User, Password, From).
    // Without it the message is only written to the console in Development, so links can still be tested.
    public class SkillSwapEmailSender : IEmailSender
    {
        private readonly IWebHostEnvironment _environment;
        private readonly IConfiguration _configuration;
        private readonly ILogger<SkillSwapEmailSender> _logger;

        public SkillSwapEmailSender(IWebHostEnvironment environment, IConfiguration configuration,
            ILogger<SkillSwapEmailSender> logger)
        {
            _environment = environment;
            _configuration = configuration;
            _logger = logger;
        }

        public async Task SendEmailAsync(string email, string subject, string htmlMessage)
        {
            var host = _configuration["Smtp:Host"];

            if (string.IsNullOrWhiteSpace(host))
            {
                if (_environment.IsDevelopment())
                    _logger.LogInformation("DEV EMAIL to {Email} | {Subject} | {Body}", email, subject, htmlMessage);
                else
                    _logger.LogWarning("Email '{Subject}' was not sent: Smtp:Host is not configured.", subject);
                return;
            }

            try
            {
                var from = _configuration["Smtp:From"] ?? _configuration["Smtp:User"] ?? "no-reply@skillswap.local";
                using var client = new SmtpClient(host, _configuration.GetValue("Smtp:Port", 587))
                {
                    EnableSsl = _configuration.GetValue("Smtp:EnableSsl", true),
                    Credentials = new NetworkCredential(_configuration["Smtp:User"], _configuration["Smtp:Password"])
                };
                using var message = new MailMessage(from, email, subject, htmlMessage) { IsBodyHtml = true };
                await client.SendMailAsync(message);
            }
            catch (Exception ex)
            {
                // A mail problem must not crash registration or password reset.
                _logger.LogError(ex, "Could not send email '{Subject}'.", subject);
            }
        }
    }
}
