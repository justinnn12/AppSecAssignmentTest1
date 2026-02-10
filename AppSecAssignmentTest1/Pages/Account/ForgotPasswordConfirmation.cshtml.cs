using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using System.IO;
using System.Text.RegularExpressions;

namespace AppSecAssignmentTest1.Pages.Account
{
    public class ForgotPasswordConfirmationModel : PageModel
    {
        private readonly IWebHostEnvironment _env;
        private readonly ILogger<ForgotPasswordConfirmationModel> _logger;
        public string ResetLink { get; private set; } = string.Empty;
        public bool ShowResetLink { get; private set; } = false;

        public ForgotPasswordConfirmationModel(IWebHostEnvironment env, ILogger<ForgotPasswordConfirmationModel> logger)
        {
            _env = env;
            _logger = logger;
        }

        public void OnGet()
        {
            // Only show link in Development
            if (!_env.IsDevelopment())
            {
                ShowResetLink = false;
                return;
            }

            try
            {
                var path = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "dev-emails.log");
                if (!System.IO.File.Exists(path))
                {
                    ShowResetLink = false;
                    return;
                }

                var content = System.IO.File.ReadAllText(path);

                // Find the last href that targets ResetPassword page
                // This regex finds href=".../Account/ResetPassword?...token..."
                var matches = Regex.Matches(content, "href\\s*=\\s*\"([^\"]*/Account/ResetPassword[^\"]*)\"", RegexOptions.IgnoreCase);
                if (matches.Count > 0)
                {
                    ResetLink = matches[matches.Count - 1].Groups[1].Value;
                    ShowResetLink = !string.IsNullOrEmpty(ResetLink);
                }
                else
                {
                    ShowResetLink = false;
                }
            }
            catch (System.Exception ex)
            {
                _logger.LogError(ex, "Failed to read dev email log");
                ShowResetLink = false;
            }
        }
    }
}