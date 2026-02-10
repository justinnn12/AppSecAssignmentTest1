using AppSecAssignmentTest1.Services;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using System.ComponentModel.DataAnnotations;
using System.Threading.Tasks;

namespace AppSecAssignmentTest1.Pages.Account
{
    // Development-only page to reset a user's password without email.
    public class DevResetPasswordModel : PageModel
    {
        private readonly IWebHostEnvironment _env;
        private readonly UserManager<IdentityUser> _userManager;
        private readonly PasswordHistoryService _passwordHistoryService;
        private readonly ILogger<DevResetPasswordModel> _logger;

        public DevResetPasswordModel(
            IWebHostEnvironment env,
            UserManager<IdentityUser> userManager,
            PasswordHistoryService passwordHistoryService,
            ILogger<DevResetPasswordModel> logger)
        {
            _env = env;
            _userManager = userManager;
            _passwordHistoryService = passwordHistoryService;
            _logger = logger;
        }

        [BindProperty]
        public InputModel Input { get; set; }

        public class InputModel
        {
            [Required]
            [EmailAddress]
            public string Email { get; set; }

            [Required]
            [StringLength(100, MinimumLength = 12)]
            public string NewPassword { get; set; }

            [Required]
            [Compare(nameof(NewPassword))]
            public string ConfirmNewPassword { get; set; }
        }

        public IActionResult OnGet()
        {
            // Protect this action: only run in Development
            if (!_env.IsDevelopment())
                return NotFound();

            return Page();
        }

        public async Task<IActionResult> OnPostAsync()
        {
            if (!_env.IsDevelopment())
                return NotFound();

            if (!ModelState.IsValid)
                return Page();

            var user = await _userManager.FindByEmailAsync(Input.Email);
            if (user == null)
            {
                // Do not reveal user presence; show success to mimic normal flow
                TempData["DevResetResult"] = "If the account exists, the password was reset.";
                return RedirectToPage("/Account/ResetPasswordConfirmation");
            }

            // Generate a password-reset token and immediately consume it to reset the password.
            var token = await _userManager.GeneratePasswordResetTokenAsync(user);
            var result = await _userManager.ResetPasswordAsync(user, token, Input.NewPassword);
            if (!result.Succeeded)
            {
                foreach (var error in result.Errors)
                    ModelState.AddModelError(string.Empty, error.Description);

                _logger.LogWarning("Dev password reset failed for {Email}: {Errors}", Input.Email, string.Join(", ", result.Errors));
                return Page();
            }

            // Record new password in history
            await _passwordHistoryService.AddPasswordToHistoryAsync(user);

            // Optionally: reset lockout and failed access count
            await _userManager.ResetAccessFailedCountAsync(user);
            await _userManager.SetLockoutEndDateAsync(user, null);

            _logger.LogInformation("Dev password reset successful for {Email}", Input.Email);
            TempData["DevResetResult"] = "Password reset successful (development).";

            return RedirectToPage("/Account/ResetPasswordConfirmation");
        }
    }
}