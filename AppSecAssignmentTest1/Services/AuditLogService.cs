using AppSecAssignmentTest1.Model;
using AppSecAssignmentTest1.Models;
using Microsoft.AspNetCore.Http;

namespace AppSecAssignmentTest1.Services
{
    public class AuditLogService
    {
        private readonly AuthDbContext _context;
        private readonly IHttpContextAccessor _httpContextAccessor;

        public AuditLogService(AuthDbContext context, IHttpContextAccessor httpContextAccessor)
        {
            _context = context;
            _httpContextAccessor = httpContextAccessor;
        }

        public async Task LogActivityAsync(string userEmail, string activity, bool isSuccessful, string additionalInfo = null)
        {
            var httpContext = _httpContextAccessor.HttpContext;

            var auditLog = new AuditLog
            {
                UserEmail = userEmail ?? "Anonymous",
                Activity = activity,
                Timestamp = DateTime.UtcNow,
                IpAddress = httpContext?.Connection?.RemoteIpAddress?.ToString() ?? "Unknown",
                UserAgent = httpContext?.Request?.Headers["User-Agent"].ToString() ?? "Unknown",
                IsSuccessful = isSuccessful,
                AdditionalInfo = additionalInfo
            };

            _context.AuditLogs.Add(auditLog);
            await _context.SaveChangesAsync();
        }

        public async Task LogLoginAttemptAsync(string email, bool isSuccessful, string reason = null)
        {
            await LogActivityAsync(email, "Login Attempt", isSuccessful, reason);
        }

        public async Task LogLogoutAsync(string email)
        {
            await LogActivityAsync(email, "Logout", true, "User logged out successfully");
        }

        public async Task LogRegistrationAsync(string email, bool isSuccessful)
        {
            await LogActivityAsync(email, "Registration", isSuccessful, "New user registration");
        }

        public async Task LogSessionTimeoutAsync(string email)
        {
            await LogActivityAsync(email, "Session Timeout", true, "Session expired");
        }

        public async Task LogMultipleLoginDetectedAsync(string email)
        {
            await LogActivityAsync(email, "Multiple Login Detected", true, "User logged in from another location");
        }
    }
}