using Microsoft.Extensions.Logging;
using System;
using System.IO;
using System.Threading.Tasks;

namespace AppSecAssignmentTest1.Services
{
    public class DevSmsSender : ISmsSender
    {
        private readonly ILogger<DevSmsSender> _logger;
        private static readonly object _fileLock = new object();
        private readonly string _logFilePath;

        public DevSmsSender(ILogger<DevSmsSender> logger)
        {
            _logger = logger;
            _logFilePath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "dev-sms.log");
            try
            {
                var dir = Path.GetDirectoryName(_logFilePath);
                if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Could not create dev-sms log directory");
            }
        }

        public Task SendSmsAsync(string phoneNumber, string message)
        {
            try
            {
                _logger.LogInformation("DevSmsSender -> To: {Phone}", phoneNumber);
                var entry = $"[{DateTime.UtcNow:O}] To: {phoneNumber}\nMessage:\n{message}\n\n---\n";
                lock (_fileLock)
                {
                    File.AppendAllText(_logFilePath, entry);
                }
                _logger.LogInformation("DevSmsSender wrote SMS to {Path}", _logFilePath);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to write dev SMS");
            }
            return Task.CompletedTask;
        }
    }
}
