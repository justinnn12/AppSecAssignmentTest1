
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using System.IO;

namespace AppSecAssignmentTest1.Pages.Dev
{
    public class DevEmailsModel : PageModel
    {
        private readonly IWebHostEnvironment _env;
        private readonly ILogger<DevEmailsModel> _logger;
        public string LogContents { get; private set; } = "";

        public DevEmailsModel(IWebHostEnvironment env, ILogger<DevEmailsModel> logger)
        {
            _env = env;
            _logger = logger;
        }

        public IActionResult OnGet()
        {
            //if (!_env.IsDevelopment())
            //{
            //    return NotFound();
            //}

            try
            {
                var path = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "dev-emails.log");
                if (System.IO.File.Exists(path))
                {
                    LogContents = System.IO.File.ReadAllText(path);
                }
                else
                {
                    LogContents = "(no dev-emails.log file found)";
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Reading dev email log failed");
                LogContents = "(error reading dev-emails.log)";
            }

            return Page();
        }
    }
}