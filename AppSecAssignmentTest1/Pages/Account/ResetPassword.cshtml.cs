//using AppSecAssignmentTest1.Services;
//using Microsoft.AspNetCore.Identity;
//using Microsoft.AspNetCore.Mvc;
//using Microsoft.AspNetCore.Mvc.RazorPages;
//using System.ComponentModel.DataAnnotations;
//using System.Net; // for UrlDecode
//using Microsoft.Extensions.Logging;

//namespace AppSecAssignmentTest1.Pages.Account
//{
//    public class ResetPasswordModel : PageModel
//    {
//        private readonly UserManager<IdentityUser> _userManager;
//        private readonly PasswordHistoryService _passwordHistoryService;
//        private readonly ILogger<ResetPasswordModel> _logger; // added logger

//        public ResetPasswordModel(UserManager<IdentityUser> userManager, PasswordHistoryService passwordHistoryService, ILogger<ResetPasswordModel> logger)
//        {
//            _userManager = userManager;
//            _passwordHistoryService = passwordHistoryService;
//            _logger = logger;
//        }

//        [BindProperty]
//        public InputModel Input { get; set; }

//        public class InputModel
//        {
//            [Required]
//            public string UserId { get; set; }

//            [Required]
//            public string Token { get; set; }

//            [Required]
//            [StringLength(100, MinimumLength = 12)]
//            public string NewPassword { get; set; }

//            [Required]
//            [Compare(nameof(NewPassword))]
//            public string ConfirmNewPassword { get; set; }
//        }

//        // Decode token coming from query string and populate Input.Token with decoded value
//        public void OnGet(string userId, string token)
//        {
//            Input = new InputModel
//            {
//                UserId = userId,
//                Token = string.IsNullOrEmpty(token) ? string.Empty : WebUtility.UrlDecode(token)
//            };
//        }

//        public async Task<IActionResult> OnPostAsync()
//        {
//            if (!ModelState.IsValid) return Page();

//            try
//            {
//                var user = await _userManager.FindByIdAsync(Input.UserId);
//                if (user == null) return RedirectToPage("/Account/ResetPasswordConfirmation");

//                // Check history before resetting
//                var reused = await _passwordHistoryService.IsPasswordReusedAsync(user, Input.NewPassword, historyCount: 2);
//                if (reused)
//                {
//                    ModelState.AddModelError("", "You cannot reuse your last 2 passwords.");
//                    return Page();
//                }

//                var result = await _userManager.ResetPasswordAsync(user, Input.Token, Input.NewPassword);
//                if (!result.Succeeded)
//                {
//                    foreach (var e in result.Errors) ModelState.AddModelError("", e.Description);
//                    return Page();
//                }

//                // Record new password in history
//                await _passwordHistoryService.AddPasswordToHistoryAsync(user);

//                _logger.LogInformation("Password reset successful for user {UserId}", Input.UserId);

//                return RedirectToPage("/Account/ResetPasswordConfirmation");
//            }
//            catch (Exception ex)
//            {
//                _logger.LogError(ex, "Error in ResetPassword OnPost for user {UserId}", Input?.UserId);
//                ModelState.AddModelError("", "An error occurred while resetting your password. Please try again later.");
//                return Page();
//            }
//        }
//    }
//}

using AppSecAssignmentTest1.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Logging;
using System.ComponentModel.DataAnnotations;
using System.Text;

namespace AppSecAssignmentTest1.Pages.Account
{
    public class ResetPasswordModel : PageModel
    {
        private readonly UserManager<IdentityUser> _userManager;
        private readonly PasswordHistoryService _passwordHistoryService;
        private readonly ILogger<ResetPasswordModel> _logger;

        public ResetPasswordModel(
            UserManager<IdentityUser> userManager,
            PasswordHistoryService passwordHistoryService,
            ILogger<ResetPasswordModel> logger)
        {
            _userManager = userManager;
            _passwordHistoryService = passwordHistoryService;
            _logger = logger;
        }

        [BindProperty]
        public InputModel Input { get; set; } = new InputModel();

        public class InputModel
        {
            [Required]
            public string UserId { get; set; } = string.Empty;

            [Required]
            public string Token { get; set; } = string.Empty;

            [Required]
            [StringLength(100, MinimumLength = 12)]
            public string NewPassword { get; set; } = string.Empty;

            [Required]
            [Compare(nameof(NewPassword))]
            public string ConfirmNewPassword { get; set; } = string.Empty;
        }

        // Accepts base64-url token in query string and decodes it for the form
        public void OnGet(string userId, string token)
        {
            Input = new InputModel
            {
                UserId = userId ?? string.Empty,
                Token = string.IsNullOrEmpty(token)
                    ? string.Empty
                    : Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(token))
            };
        }

        public async Task<IActionResult> OnPostAsync()
        {
            if (!ModelState.IsValid)
                return Page();

            try
            {
                var user = await _userManager.FindByIdAsync(Input.UserId);
                if (user == null)
                {
                    // Redirect to confirmation to avoid revealing user existence
                    return RedirectToPage("/Account/ResetPasswordConfirmation");
                }

                // Enforce password history (prevent reuse of last 2)
                var isReused = await _passwordHistoryService.IsPasswordReusedAsync(user, Input.NewPassword, historyCount: 2);
                if (isReused)
                {
                    ModelState.AddModelError(string.Empty, "You cannot reuse your last 2 passwords.");
                    return Page();
                }

                var result = await _userManager.ResetPasswordAsync(user, Input.Token, Input.NewPassword);
                if (!result.Succeeded)
                {
                    foreach (var err in result.Errors)
                        ModelState.AddModelError(string.Empty, err.Description);

                    return Page();
                }

                // Record new password in history
                await _passwordHistoryService.AddPasswordToHistoryAsync(user);

                _logger.LogInformation("Password reset completed for user {UserId}", user.Id);

                return RedirectToPage("/Account/ResetPasswordConfirmation");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in ResetPassword OnPost for {UserId}", Input?.UserId);
                ModelState.AddModelError(string.Empty, "An error occurred while resetting your password. Please try again later.");
                return Page();
            }
        }
    }
}