using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.Extensions.Logging;
using System;
using System.IO;
using System.Threading.Tasks;

namespace AppSecAssignmentTest1.Services
{
    // Development email sender: logs and writes messages to wwwroot/dev-emails.log
    public class DevEmailSender : IEmailSender
    {
        private readonly ILogger<DevEmailSender> _logger;
        private static readonly object _fileLock = new object();
        private readonly string _logFilePath;

        public DevEmailSender(ILogger<DevEmailSender> logger)
        {
            _logger = logger;
            // write to wwwroot so you can open it in the browser during development
            _logFilePath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "dev-emails.log");
            try
            {
                var wwwroot = Path.GetDirectoryName(_logFilePath);
                if (!Directory.Exists(wwwroot))
                    Directory.CreateDirectory(wwwroot);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Could not ensure wwwroot exists for dev email log");
            }
        }

        public Task SendEmailAsync(string email, string subject, string htmlMessage)
        {
            try
            {
                _logger.LogInformation("DevEmailSender -> To: {Email} Subject: {Subject}", email, subject);

                var entry = $"[{DateTime.UtcNow:O}] To: {email}\nSubject: {subject}\nMessage:\n{htmlMessage}\n\n---\n";

                // Append to file (safe)
                lock (_fileLock)
                {
                    File.AppendAllText(_logFilePath, entry);
                }

                _logger.LogInformation("DevEmailSender wrote dev email to {Path}", _logFilePath);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to write dev email to file");
            }

            return Task.CompletedTask;
        }
    }
}