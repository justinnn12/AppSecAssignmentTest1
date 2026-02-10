
//using AppSecAssignmentTest1.Services;
//using AppSecAssignmentTest1.ViewModels;
//using Microsoft.AspNetCore.Identity;
//using Microsoft.AspNetCore.Mvc;
//using Microsoft.AspNetCore.Mvc.RazorPages;
//using System.Security.Claims;

//namespace AppSecAssignmentTest1.Pages
//{
//    public class LoginModel : PageModel
//    {
//        [BindProperty]
//        public Login LModel { get; set; }

//        [BindProperty]
//        public string RecaptchaToken { get; set; }

//        private readonly SignInManager<IdentityUser> signInManager;
//        private readonly UserManager<IdentityUser> userManager;
//        private readonly AuditLogService _auditLogService;
//        private readonly GoogleReCaptchaService _recaptchaService;

//        public string ErrorMessage { get; set; }

//        public LoginModel(
//            SignInManager<IdentityUser> signInManager,
//            UserManager<IdentityUser> userManager,
//            AuditLogService auditLogService,
//            GoogleReCaptchaService recaptchaService)
//        {
//            this.signInManager = signInManager;
//            this.userManager = userManager;
//            _auditLogService = auditLogService;
//            _recaptchaService = recaptchaService; // keep original field name consistent below
//        }

//        public void OnGet()
//        {
//        }

//        public async Task<IActionResult> OnPostAsync()
//        {
//            // Verify reCAPTCHA token first
//            var recaptchaResult = await _recaptchaService.VerifyTokenAsync(RecaptchaToken, "login", 0.5);
//            if (!recaptchaResult.Success)
//            {
//                await _auditLogService.LogLoginAttemptAsync(LModel?.Email ?? "Unknown", false, "reCAPTCHA failed");
//                ModelState.AddModelError("", "reCAPTCHA verification failed. Please try again.");
//                return Page();
//            }

//            if (!ModelState.IsValid)
//                return Page();

//            var user = await userManager.FindByEmailAsync(LModel.Email);

//            if (user == null)
//            {
//                await _auditLogService.LogLoginAttemptAsync(LModel.Email, false, "User not found");
//                ModelState.AddModelError("", "Invalid login attempt.");
//                return Page();
//            }

//            // Check if account is locked out
//            if (await userManager.IsLockedOutAsync(user))
//            {
//                var lockoutEnd = await userManager.GetLockoutEndDateAsync(user);
//                var remainingTime = lockoutEnd.HasValue
//                    ? (lockoutEnd.Value - DateTimeOffset.UtcNow).TotalMinutes
//                    : 0;

//                await _auditLogService.LogLoginAttemptAsync(
//                    LModel.Email,
//                    false,
//                    $"Account locked. Remaining time: {Math.Ceiling(remainingTime)} minutes");

//                ModelState.AddModelError("",
//                    $"Account locked due to multiple failed login attempts. Please try again in {Math.Ceiling(remainingTime)} minute(s).");
//                return Page();
//            }

//            // Attempt login with lockout enabled (Rate Limiting)
//            var result = await signInManager.PasswordSignInAsync(
//                user,
//                LModel.Password,
//                LModel.RememberMe,
//                lockoutOnFailure: true);

//            if (result.Succeeded)
//            {
//                // ----- MULTIPLE LOGIN DETECTION START -----
//                var claims = await userManager.GetClaimsAsync(user);
//                var existingSessionClaim = claims.FirstOrDefault(c => c.Type == "SessionId");

//                if (existingSessionClaim != null)
//                {
//                    // Log multiple login detection
//                    await _auditLogService.LogMultipleLoginDetectedAsync(LModel.Email);

//                    // Remove old session claim
//                    await userManager.RemoveClaimAsync(user, existingSessionClaim);
//                }
//                // ----- MULTIPLE LOGIN DETECTION END -----

//                // ----- SESSION MANAGEMENT START -----
//                // Create a new session ID
//                var sessionId = Guid.NewGuid().ToString();

//                // Store session data
//                HttpContext.Session.SetString("SessionId", sessionId);
//                HttpContext.Session.SetString("UserEmail", user.Email);

//                // Get user claims and store in session
//                var firstName = claims.FirstOrDefault(c => c.Type == "FirstName")?.Value ?? "";
//                var lastName = claims.FirstOrDefault(c => c.Type == "LastName")?.Value ?? "";
//                var creditCardNo = claims.FirstOrDefault(c => c.Type == "CreditCardNo")?.Value ?? "";
//                var mobileNo = claims.FirstOrDefault(c => c.Type == "MobileNo")?.Value ?? "";
//                var billingAddress = claims.FirstOrDefault(c => c.Type == "BillingAddress")?.Value ?? "";
//                var shippingAddress = claims.FirstOrDefault(c => c.Type == "ShippingAddress")?.Value ?? "";
//                var photoPath = claims.FirstOrDefault(c => c.Type == "PhotoPath")?.Value ?? "";

//                HttpContext.Session.SetString("FirstName", firstName);
//                HttpContext.Session.SetString("LastName", lastName);
//                HttpContext.Session.SetString("CreditCardNo", creditCardNo); // Stored encrypted
//                HttpContext.Session.SetString("MobileNo", mobileNo);
//                HttpContext.Session.SetString("BillingAddress", billingAddress);
//                HttpContext.Session.SetString("ShippingAddress", shippingAddress);
//                HttpContext.Session.SetString("PhotoPath", photoPath);

//                // Add new session claim
//                await userManager.AddClaimAsync(user, new Claim("SessionId", sessionId));
//                // ----- SESSION MANAGEMENT END -----

//                // Log successful login
//                await _auditLogService.LogLoginAttemptAsync(LModel.Email, true, "Login successful");

//                return RedirectToPage("Index");
//            }
//            else if (result.IsLockedOut)
//            {
//                await _auditLogService.LogLoginAttemptAsync(
//                    LModel.Email,
//                    false,
//                    "Account locked after multiple failed attempts");

//                ModelState.AddModelError("",
//                    "Account locked due to multiple failed login attempts. Please try again in 30 seconds.");
//            }
//            else
//            {
//                // Get current failed access count
//                var failedCount = await userManager.GetAccessFailedCountAsync(user);
//                var remainingAttempts = 3 - failedCount;

//                await _auditLogService.LogLoginAttemptAsync(
//                    LModel.Email,
//                    false,
//                    $"Invalid password. Remaining attempts: {remainingAttempts}");

//                if (remainingAttempts > 0)
//                {
//                    ModelState.AddModelError("",
//                        $"Invalid login attempt. You have {remainingAttempts} attempt(s) remaining.");
//                }
//                else
//                {
//                    ModelState.AddModelError("", "Invalid login attempt.");
//                }
//            }

//            return Page();
//        }
//    }
//}


using AppSecAssignmentTest1.Services;
using AppSecAssignmentTest1.ViewModels;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Security.Claims;
using System.Text.RegularExpressions;

namespace AppSecAssignmentTest1.Pages
{
    [ValidateAntiForgeryToken] // CSRF Protection
    public class LoginModel : PageModel
    {
        [BindProperty]
        public Login LModel { get; set; }

        [BindProperty]
        public string RecaptchaToken { get; set; }

        private readonly SignInManager<IdentityUser> signInManager;
        private readonly UserManager<IdentityUser> userManager;
        private readonly AuditLogService _auditLogService;
        private readonly GoogleReCaptchaService _recaptchaService;

        public string ErrorMessage { get; set; }

        public LoginModel(
            SignInManager<IdentityUser> signInManager,
            UserManager<IdentityUser> userManager,
            AuditLogService auditLogService,
            GoogleReCaptchaService recaptchaService)
        {
            this.signInManager = signInManager;
            this.userManager = userManager;
            _auditLogService = auditLogService;
            _recaptchaService = recaptchaService;
        }

        public void OnGet()
        {
        }

        public async Task<IActionResult> OnPostAsync()
        {
            // Verify reCAPTCHA token first (Bot protection)
            var recaptchaResult = await _recaptchaService.VerifyTokenAsync(RecaptchaToken, "login", 0.5);
            if (!recaptchaResult.Success)
            {
                await _auditLogService.LogLoginAttemptAsync(LModel?.Email ?? "Unknown", false, "reCAPTCHA failed");
                ModelState.AddModelError("", "reCAPTCHA verification failed. Please try again.");
                return Page();
            }

            if (!ModelState.IsValid)
                return Page();

            // SERVER-SIDE INPUT VALIDATION & SANITIZATION

            // 1. Email Validation and Sanitization
            if (string.IsNullOrWhiteSpace(LModel.Email))
            {
                ModelState.AddModelError("LModel.Email", "Email is required.");
                return Page();
            }

            // Sanitize email: trim, lowercase, remove dangerous characters
            var sanitizedEmail = SanitizeEmail(LModel.Email);

            // Validate email format (prevent injection attacks)
            if (!IsValidEmail(sanitizedEmail))
            {
                await _auditLogService.LogLoginAttemptAsync(sanitizedEmail, false, "Invalid email format");
                ModelState.AddModelError("LModel.Email", "Invalid email format.");
                return Page();
            }

            // 2. Password Validation
            if (string.IsNullOrWhiteSpace(LModel.Password))
            {
                ModelState.AddModelError("LModel.Password", "Password is required.");
                return Page();
            }

            // Check password length (prevent brute force of short passwords)
            if (LModel.Password.Length < 12 || LModel.Password.Length > 100)
            {
                await _auditLogService.LogLoginAttemptAsync(sanitizedEmail, false, "Invalid password length");
                ModelState.AddModelError("LModel.Password", "Invalid password.");
                return Page();
            }

            // Sanitize password (remove potential XSS/injection attempts)
            var sanitizedPassword = SanitizeInput(LModel.Password);

            // Find user with sanitized email
            var user = await userManager.FindByEmailAsync(sanitizedEmail);

            if (user == null)
            {
                await _auditLogService.LogLoginAttemptAsync(sanitizedEmail, false, "User not found");
                ModelState.AddModelError("", "Invalid login attempt.");
                return Page();
            }

            // Check if account is locked out
            if (await userManager.IsLockedOutAsync(user))
            {
                var lockoutEnd = await userManager.GetLockoutEndDateAsync(user);
                var remainingTime = lockoutEnd.HasValue
                    ? (lockoutEnd.Value - DateTimeOffset.UtcNow).TotalMinutes
                    : 0;

                await _auditLogService.LogLoginAttemptAsync(
                    sanitizedEmail,
                    false,
                    $"Account locked. Remaining time: {Math.Ceiling(remainingTime)} minutes");

                ModelState.AddModelError("",
                    $"Account locked due to multiple failed login attempts. Please try again in {Math.Ceiling(remainingTime)} minute(s).");
                return Page();
            }

            // Attempt login with lockout enabled (Rate Limiting)
            var result = await signInManager.PasswordSignInAsync(
                user,
                sanitizedPassword,
                LModel.RememberMe,
                lockoutOnFailure: true);

            if (result.Succeeded)
            {
                // ----- MULTIPLE LOGIN DETECTION START -----
                var claims = await userManager.GetClaimsAsync(user);
                var existingSessionClaim = claims.FirstOrDefault(c => c.Type == "SessionId");

                if (existingSessionClaim != null)
                {
                    // Log multiple login detection
                    await _auditLogService.LogMultipleLoginDetectedAsync(sanitizedEmail);

                    // Remove old session claim
                    await userManager.RemoveClaimAsync(user, existingSessionClaim);
                }
                // ----- MULTIPLE LOGIN DETECTION END -----

                // ----- SESSION MANAGEMENT START -----
                // Create a new session ID
                var sessionId = Guid.NewGuid().ToString();

                // Store session data
                HttpContext.Session.SetString("SessionId", sessionId);
                HttpContext.Session.SetString("UserEmail", user.Email);

                // Get user claims and store in session (already sanitized during registration)
                var firstName = claims.FirstOrDefault(c => c.Type == "FirstName")?.Value ?? "";
                var lastName = claims.FirstOrDefault(c => c.Type == "LastName")?.Value ?? "";
                var creditCardNo = claims.FirstOrDefault(c => c.Type == "CreditCardNo")?.Value ?? "";
                var mobileNo = claims.FirstOrDefault(c => c.Type == "MobileNo")?.Value ?? "";
                var billingAddress = claims.FirstOrDefault(c => c.Type == "BillingAddress")?.Value ?? "";
                var shippingAddress = claims.FirstOrDefault(c => c.Type == "ShippingAddress")?.Value ?? "";
                var photoPath = claims.FirstOrDefault(c => c.Type == "PhotoPath")?.Value ?? "";

                HttpContext.Session.SetString("FirstName", firstName);
                HttpContext.Session.SetString("LastName", lastName);
                HttpContext.Session.SetString("CreditCardNo", creditCardNo); // Stored encrypted
                HttpContext.Session.SetString("MobileNo", mobileNo);
                HttpContext.Session.SetString("BillingAddress", billingAddress);
                HttpContext.Session.SetString("ShippingAddress", shippingAddress);
                HttpContext.Session.SetString("PhotoPath", photoPath);

                // Add new session claim
                await userManager.AddClaimAsync(user, new Claim("SessionId", sessionId));
                // ----- SESSION MANAGEMENT END -----

                // Log successful login
                await _auditLogService.LogLoginAttemptAsync(sanitizedEmail, true, "Login successful");

                return RedirectToPage("Index");
            }
            else if (result.IsLockedOut)
            {
                await _auditLogService.LogLoginAttemptAsync(
                    sanitizedEmail,
                    false,
                    "Account locked after multiple failed attempts");

                ModelState.AddModelError("",
                    "Account locked due to multiple failed login attempts. Please try again in 5 minutes.");
            }
            else
            {
                // Get current failed access count
                var failedCount = await userManager.GetAccessFailedCountAsync(user);
                var remainingAttempts = 3 - failedCount;

                await _auditLogService.LogLoginAttemptAsync(
                    sanitizedEmail,
                    false,
                    $"Invalid password. Remaining attempts: {remainingAttempts}");

                if (remainingAttempts > 0)
                {
                    ModelState.AddModelError("",
                        $"Invalid login attempt. You have {remainingAttempts} attempt(s) remaining.");
                }
                else
                {
                    ModelState.AddModelError("", "Invalid login attempt.");
                }
            }

            return Page();
        }

        // SECURITY HELPER METHODS

        /// <summary>
        /// Sanitizes email input to prevent injection attacks
        /// </summary>
        private string SanitizeEmail(string email)
        {
            if (string.IsNullOrWhiteSpace(email))
                return string.Empty;

            // Trim whitespace
            email = email.Trim();

            // Convert to lowercase
            email = email.ToLowerInvariant();

            // Remove any HTML tags (XSS prevention)
            email = Regex.Replace(email, "<.*?>", string.Empty);

            // Remove SQL injection attempts
            email = email.Replace("'", "")
                         .Replace("\"", "")
                         .Replace(";", "")
                         .Replace("--", "")
                         .Replace("/*", "")
                         .Replace("*/", "")
                         .Replace("xp_", "")
                         .Replace("sp_", "")
                         .Replace("exec", "", StringComparison.OrdinalIgnoreCase)
                         .Replace("execute", "", StringComparison.OrdinalIgnoreCase)
                         .Replace("select", "", StringComparison.OrdinalIgnoreCase)
                         .Replace("insert", "", StringComparison.OrdinalIgnoreCase)
                         .Replace("update", "", StringComparison.OrdinalIgnoreCase)
                         .Replace("delete", "", StringComparison.OrdinalIgnoreCase)
                         .Replace("drop", "", StringComparison.OrdinalIgnoreCase)
                         .Replace("create", "", StringComparison.OrdinalIgnoreCase)
                         .Replace("alter", "", StringComparison.OrdinalIgnoreCase);

            // Limit length (prevent buffer overflow)
            if (email.Length > 100)
                email = email.Substring(0, 100);

            return email;
        }

        /// <summary>
        /// Validates email format using regex
        /// </summary>
        private bool IsValidEmail(string email)
        {
            if (string.IsNullOrWhiteSpace(email))
                return false;

            try
            {
                // RFC 5322 compliant email regex (simplified)
                var emailPattern = @"^[a-zA-Z0-9._%+-]+@[a-zA-Z0-9.-]+\.[a-zA-Z]{2,}$";
                return Regex.IsMatch(email, emailPattern, RegexOptions.IgnoreCase, TimeSpan.FromMilliseconds(250));
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// Sanitizes general text input to prevent XSS and injection
        /// </summary>
        private string SanitizeInput(string input)
        {
            if (string.IsNullOrWhiteSpace(input))
                return string.Empty;

            // Remove HTML tags
            input = Regex.Replace(input, "<.*?>", string.Empty);

            // Remove script tags specifically
            input = Regex.Replace(input, "<script.*?</script>", string.Empty, RegexOptions.IgnoreCase);

            // Remove SQL injection keywords
            var dangerousPatterns = new[]
            {
                "exec", "execute", "select", "insert", "update", "delete",
                "drop", "create", "alter", "union", "script", "javascript",
                "onerror", "onload", "eval"
            };

            foreach (var pattern in dangerousPatterns)
            {
                input = Regex.Replace(input, pattern, string.Empty, RegexOptions.IgnoreCase);
            }

            return input;
        }
    }
}
