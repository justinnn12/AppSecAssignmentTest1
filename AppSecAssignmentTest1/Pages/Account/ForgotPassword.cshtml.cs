using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Logging;
using System.ComponentModel.DataAnnotations;
using AppSecAssignmentTest1.Services;
using Microsoft.EntityFrameworkCore;

namespace AppSecAssignmentTest1.Pages.Account
{
    public class ForgotPasswordModel : PageModel
    {
        private readonly UserManager<IdentityUser> _userManager;
        private readonly IEmailSender _emailSender;
        private readonly ISmsSender _smsSender;
        private readonly ILogger<ForgotPasswordModel> _logger;

        public ForgotPasswordModel(
            UserManager<IdentityUser> userManager,
            IEmailSender emailSender,
            ISmsSender smsSender,
            ILogger<ForgotPasswordModel> logger)
        {
            _userManager = userManager;
            _emailSender = emailSender;
            _smsSender = smsSender;
            _logger = logger;
        }

        [BindProperty]
        public InputModel Input { get; set; } = new InputModel();

        public class InputModel
        {
            // Email and PhoneNumber are both accepted. At least one must be supplied.
            [EmailAddress(ErrorMessage = "Invalid email address")]
            public string? Email { get; set; }

            [Phone(ErrorMessage = "Invalid phone number")]
            public string? PhoneNumber { get; set; }
        }

        public void OnGet() { }

        public async Task<IActionResult> OnPostAsync()
        {
            // Require at least email or phone
            if (string.IsNullOrWhiteSpace(Input.Email) && string.IsNullOrWhiteSpace(Input.PhoneNumber))
            {
                ModelState.AddModelError(string.Empty, "Please provide an email or phone number to receive reset instructions.");
                return Page();
            }

            if (!ModelState.IsValid) return Page();

            try
            {
                IdentityUser? user = null;

                // Prefer lookup by email if supplied
                if (!string.IsNullOrWhiteSpace(Input.Email))
                {
                    user = await _userManager.FindByEmailAsync(Input.Email);
                }

                // If not found and phone provided, try lookup by phone stored on user
                if (user == null && !string.IsNullOrWhiteSpace(Input.PhoneNumber))
                {
                    user = await _userManager.Users
                        .FirstOrDefaultAsync(u => u.PhoneNumber == Input.PhoneNumber);
                }

                // If user not found, still redirect to confirmation (avoid revealing existence)
                if (user == null)
                {
                    _logger.LogInformation("ForgotPassword: no user found for Email={Email} Phone={Phone}", Input.Email, Input.PhoneNumber);
                    return RedirectToPage("/Account/ForgotPasswordConfirmation");
                }

                // Generate token and encode
                var token = await _userManager.GeneratePasswordResetTokenAsync(user);
                var encodedToken = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(token));

                var callback = Url.Page(
                    "/Account/ResetPassword",
                    null,
                    new { userId = user.Id, token = encodedToken },
                    Request.Scheme);

                // Send email if we have a valid user email
                if (!string.IsNullOrWhiteSpace(user.Email))
                {
                    var emailMessage = $"Please reset your password by clicking here: <a href=\"{callback}\">Reset Password</a>";
                    await _emailSender.SendEmailAsync(user.Email, "Reset your password", emailMessage);
                    _logger.LogInformation("Password reset email sent to {Email}", user.Email);
                }

                // Send SMS to the phone provided in form (preferred) or stored user phone
                var smsTarget = !string.IsNullOrWhiteSpace(Input.PhoneNumber) ? Input.PhoneNumber : user.PhoneNumber;
                if (!string.IsNullOrWhiteSpace(smsTarget))
                {
                    var smsMessage = $"Reset your password: {callback}";
                    await _smsSender.SendSmsAsync(smsTarget, smsMessage);
                    _logger.LogInformation("Password reset SMS sent to {Phone}", smsTarget);
                }

                return RedirectToPage("/Account/ForgotPasswordConfirmation");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "ForgotPassword failed for Email={Email} Phone={Phone}", Input?.Email, Input?.PhoneNumber);
                ModelState.AddModelError(string.Empty, "An error occurred. Please try again later.");
                return Page();
            }
        }
    }
}