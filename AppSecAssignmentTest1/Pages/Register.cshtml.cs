//using AppSecAssignmentTest1.Services;
//using AppSecAssignmentTest1.ViewModels;
//using Microsoft.AspNetCore.Identity;
//using Microsoft.AspNetCore.Mvc;
//using Microsoft.AspNetCore.Mvc.RazorPages;
//using System.Security.Claims;
//using System.Text.Encodings.Web;
//using System.Text.RegularExpressions;
//using System.Linq;

//namespace AppSecAssignmentTest1.Pages
//{
//    [ValidateAntiForgeryToken] // CSRF Protection
//    public class RegisterModel : PageModel
//    {
//        private readonly IWebHostEnvironment _env;
//        private readonly UserManager<IdentityUser> userManager;
//        private readonly SignInManager<IdentityUser> signInManager;
//        private readonly AuditLogService _auditLogService;
//        private readonly GoogleReCaptchaService _recaptchaService;
//        private readonly PasswordHistoryService _passwordHistoryService;

//        [BindProperty]
//        public Register RModel { get; set; }

//        [BindProperty]
//        public string RecaptchaToken { get; set; }

//        public RegisterModel(
//            UserManager<IdentityUser> userManager,
//            SignInManager<IdentityUser> signInManager,
//            IWebHostEnvironment env,
//            AuditLogService auditLogService,
//            GoogleReCaptchaService recaptchaService,
//            PasswordHistoryService passwordHistoryService)
//        {
//            this.userManager = userManager;
//            this.signInManager = signInManager;
//            _env = env;
//            _auditLogService = auditLogService;
//            _recaptchaService = recaptchaService;
//            _passwordHistoryService = passwordHistoryService;
//        }

//        public void OnGet() { }

//        public async Task<IActionResult> OnPostAsync()
//        {
//            // 1. Verify reCAPTCHA (Bot Protection)
//            var recaptchaResult = await _recaptchaService.VerifyTokenAsync(RecaptchaToken, "register", 0.5);
//            if (!recaptchaResult.Success)
//            {
//                ModelState.AddModelError("", "reCAPTCHA verification failed. Please try again.");
//                await _auditLogService.LogRegistrationAsync(RModel?.Email ?? "Unknown", false);
//                return Page();
//            }

//            if (!ModelState.IsValid)
//                return Page();

//            // 2. SERVER-SIDE INPUT VALIDATION AND SANITIZATION

//            // Photo validation (JPG only, 2MB max)
//            if (RModel.Photo != null)
//            {
//                // Check file size (2 MB)
//                if (RModel.Photo.Length > 2 * 1024 * 1024)
//                {
//                    ModelState.AddModelError("RModel.Photo", "Photo must be 2 MB or smaller.");
//                    return Page();
//                }

//                // Validate file extension
//                var extension = Path.GetExtension(RModel.Photo.FileName).ToLowerInvariant();
//                if (extension != ".jpg" && extension != ".jpeg")
//                {
//                    ModelState.AddModelError("RModel.Photo", "Only JPG files are allowed.");
//                    return Page();
//                }

//                // Verify actual file content (magic numbers) - Security best practice
//                using (var stream = RModel.Photo.OpenReadStream())
//                {
//                    var header = new byte[2];
//                    stream.Read(header, 0, 2);
//                    if (header[0] != 0xFF || header[1] != 0xD8)
//                    {
//                        ModelState.AddModelError("RModel.Photo", "File is not a valid JPG image.");
//                        return Page();
//                    }
//                }
//            }

//            // 3. SANITIZE AND VALIDATE ALL INPUTS (XSS & Injection Prevention)

//            var encoder = HtmlEncoder.Default;

//            // First Name - letters and spaces only
//            var firstName = ValidateAndSanitizeName(RModel.FirstName, "First Name");
//            if (firstName == null)
//            {
//                ModelState.AddModelError("RModel.FirstName", "First name can only contain letters and spaces.");
//                return Page();
//            }

//            // Last Name - letters and spaces only  
//            var lastName = ValidateAndSanitizeName(RModel.LastName, "Last Name");
//            if (lastName == null)
//            {
//                ModelState.AddModelError("RModel.LastName", "Last name can only contain letters and spaces.");
//                return Page();
//            }

//            // Email - validate format and sanitize
//            var email = ValidateAndSanitizeEmail(RModel.Email);
//            if (email == null)
//            {
//                ModelState.AddModelError("RModel.Email", "Invalid email format.");
//                return Page();
//            }

//            // Mobile Number - digits only
//            var mobile = ValidateAndSanitizePhone(RModel.MobileNo);
//            if (mobile == null)
//            {
//                ModelState.AddModelError("RModel.MobileNo", "Mobile number must be 8-15 digits.");
//                return Page();
//            }

//            // Credit Card - digits only, validate length
//            var ccDigits = ValidateAndSanitizeCreditCard(RModel.CreditCardNo);
//            if (ccDigits == null)
//            {
//                ModelState.AddModelError("RModel.CreditCardNo", "Invalid credit card number (must be 13-19 digits).");
//                return Page();
//            }

//            // Addresses - sanitize but allow special characters (as per requirement)
//            var billing = SanitizeText(RModel.BillingAddress, 200);
//            var shipping = SanitizeText(RModel.ShippingAddress, 200);

//            if (string.IsNullOrWhiteSpace(billing))
//            {
//                ModelState.AddModelError("RModel.BillingAddress", "Billing address is required.");
//                return Page();
//            }

//            if (string.IsNullOrWhiteSpace(shipping))
//            {
//                ModelState.AddModelError("RModel.ShippingAddress", "Shipping address is required.");
//                return Page();
//            }

//            // 4. CHECK FOR DUPLICATE EMAIL
//            var existingUser = await userManager.FindByEmailAsync(email);
//            if (existingUser != null)
//            {
//                ModelState.AddModelError("RModel.Email", "Email is already registered.");
//                await _auditLogService.LogRegistrationAsync(email, false);
//                return Page();
//            }

//            // 5. ENCRYPT CREDIT CARD (Protection of sensitive data)
//            string encryptedCreditCard = EncryptionService.Encrypt(ccDigits);

//            // 6. CREATE USER ACCOUNT
//            var user = new IdentityUser
//            {
//                UserName = email,
//                Email = email
//            };

//            var createResult = await userManager.CreateAsync(user, RModel.Password);
//            if (!createResult.Succeeded)
//            {
//                foreach (var error in createResult.Errors)
//                    ModelState.AddModelError("", error.Description);

//                await _auditLogService.LogRegistrationAsync(email, false);
//                return Page();
//            }

//            // 7. SAVE PASSWORD HISTORY (for password rotation requirement)
//            await _passwordHistoryService.AddPasswordToHistoryAsync(user);

//            // 8. SAVE PHOTO
//            var photoPath = SavePhoto(RModel.Photo);

//            // 9. STORE USER DATA AS CLAIMS (Already HTML-encoded for defense-in-depth)
//            await userManager.AddClaimAsync(user, new Claim("FirstName", encoder.Encode(firstName)));
//            await userManager.AddClaimAsync(user, new Claim("LastName", encoder.Encode(lastName)));
//            await userManager.AddClaimAsync(user, new Claim("CreditCardNo", encryptedCreditCard)); // Already encrypted
//            await userManager.AddClaimAsync(user, new Claim("MobileNo", encoder.Encode(mobile)));
//            await userManager.AddClaimAsync(user, new Claim("BillingAddress", encoder.Encode(billing)));
//            await userManager.AddClaimAsync(user, new Claim("ShippingAddress", encoder.Encode(shipping)));
//            await userManager.AddClaimAsync(user, new Claim("PhotoPath", encoder.Encode(photoPath ?? "")));

//            // 10. LOG SUCCESSFUL REGISTRATION
//            await _auditLogService.LogRegistrationAsync(email, true);

//            // 11. SIGN IN AUTOMATICALLY
//            await signInManager.SignInAsync(user, isPersistent: false);

//            // 12. CREATE SECURE SESSION
//            var sessionId = Guid.NewGuid().ToString();
//            HttpContext.Session.SetString("SessionId", sessionId);
//            HttpContext.Session.SetString("UserEmail", email);
//            HttpContext.Session.SetString("FirstName", firstName);
//            HttpContext.Session.SetString("LastName", lastName);
//            HttpContext.Session.SetString("CreditCardNo", encryptedCreditCard);
//            HttpContext.Session.SetString("MobileNo", mobile);
//            HttpContext.Session.SetString("BillingAddress", billing);
//            HttpContext.Session.SetString("ShippingAddress", shipping);
//            HttpContext.Session.SetString("PhotoPath", photoPath ?? "");

//            await userManager.AddClaimAsync(user, new Claim("SessionId", sessionId));

//            return RedirectToPage("Index");
//        }

//        // ===== SECURITY VALIDATION HELPER METHODS =====

//        /// <summary>
//        /// Validates and sanitizes name fields (letters and spaces only)
//        /// </summary>
//        private string ValidateAndSanitizeName(string name, string fieldName)
//        {
//            if (string.IsNullOrWhiteSpace(name))
//                return null;

//            name = name.Trim();

//            // Check for dangerous patterns (XSS/Injection)
//            if (ContainsDangerousPatterns(name))
//                return null;

//            // Only allow letters and spaces
//            if (!Regex.IsMatch(name, @"^[A-Za-z\s]{1,50}$"))
//                return null;

//            // Limit length
//            if (name.Length > 50)
//                name = name.Substring(0, 50);

//            return name;
//        }

//        /// <summary>
//        /// Validates and sanitizes email address
//        /// </summary>
//        private string ValidateAndSanitizeEmail(string email)
//        {
//            if (string.IsNullOrWhiteSpace(email))
//                return null;

//            email = email.Trim().ToLowerInvariant();

//            // Remove dangerous characters
//            email = Regex.Replace(email, "<.*?>", string.Empty);

//            // Validate email format
//            var emailPattern = @"^[a-zA-Z0-9._%+-]+@[a-zA-Z0-9.-]+\.[a-zA-Z]{2,}$";
//            if (!Regex.IsMatch(email, emailPattern))
//                return null;

//            // Prevent SQL injection attempts in email
//            var sqlPatterns = new[] { "'", "\"", ";", "--", "/*", "*/", "exec", "execute", "select", "insert", "update", "delete", "drop" };
//            foreach (var pattern in sqlPatterns)
//            {
//                if (email.Contains(pattern, StringComparison.OrdinalIgnoreCase))
//                    return null;
//            }

//            // Limit length
//            if (email.Length > 100)
//                return null;

//            return email;
//        }

//        /// <summary>
//        /// Validates and sanitizes phone number (digits only)
//        /// </summary>
//        private string ValidateAndSanitizePhone(string phone)
//        {
//            if (string.IsNullOrWhiteSpace(phone))
//                return null;

//            // Extract only digits
//            var digits = new string(phone.Where(char.IsDigit).ToArray());

//            // Validate length (8-15 digits)
//            if (digits.Length < 8 || digits.Length > 15)
//                return null;

//            return digits;
//        }

//        /// <summary>
//        /// Validates and sanitizes credit card number
//        /// </summary>
//        private string ValidateAndSanitizeCreditCard(string creditCard)
//        {
//            if (string.IsNullOrWhiteSpace(creditCard))
//                return null;

//            // Extract only digits
//            var digits = new string(creditCard.Where(char.IsDigit).ToArray());

//            // Validate length (13-19 digits for most credit cards)
//            if (digits.Length < 13 || digits.Length > 19)
//                return null;

//            return digits;
//        }

//        /// <summary>
//        /// Sanitizes general text input (allows special chars but removes dangerous patterns)
//        /// </summary>
//        private string SanitizeText(string text, int maxLength)
//        {
//            if (string.IsNullOrWhiteSpace(text))
//                return string.Empty;

//            text = text.Trim();

//            // Remove script tags and dangerous HTML
//            text = Regex.Replace(text, "<script.*?</script>", string.Empty, RegexOptions.IgnoreCase);
//            text = Regex.Replace(text, "javascript:", string.Empty, RegexOptions.IgnoreCase);
//            text = Regex.Replace(text, "onerror", string.Empty, RegexOptions.IgnoreCase);
//            text = Regex.Replace(text, "onload", string.Empty, RegexOptions.IgnoreCase);

//            // Remove SQL injection keywords
//            var sqlKeywords = new[] { "exec ", "execute ", "sp_", "xp_", "drop table", "drop database" };
//            foreach (var keyword in sqlKeywords)
//            {
//                text = Regex.Replace(text, keyword, string.Empty, RegexOptions.IgnoreCase);
//            }

//            // Limit length
//            if (text.Length > maxLength)
//                text = text.Substring(0, maxLength);

//            return text;
//        }

//        /// <summary>
//        /// Checks if input contains dangerous patterns (XSS/Injection)
//        /// </summary>
//        private bool ContainsDangerousPatterns(string input)
//        {
//            if (string.IsNullOrWhiteSpace(input))
//                return false;

//            var dangerousPatterns = new[]
//            {
//                "<script", "javascript:", "onerror", "onload", "eval(",
//                "<iframe", "src=", "href=", "onclick", "<?php"
//            };

//            return dangerousPatterns.Any(pattern =>
//                input.Contains(pattern, StringComparison.OrdinalIgnoreCase));
//        }

//        /// <summary>
//        /// Saves uploaded photo securely
//        /// </summary>
//        private string SavePhoto(IFormFile photo)
//        {
//            if (photo == null || photo.Length == 0)
//                return null;

//            var uploadsFolder = Path.Combine(_env.WebRootPath, "uploads");
//            if (!Directory.Exists(uploadsFolder))
//                Directory.CreateDirectory(uploadsFolder);

//            // Generate unique filename (prevents directory traversal attacks)
//            var uniqueFileName = Guid.NewGuid() + ".jpg"; // Force .jpg extension
//            var filePath = Path.Combine(uploadsFolder, uniqueFileName);

//            using (var stream = new FileStream(filePath, FileMode.Create))
//            {
//                photo.CopyTo(stream);
//            }

//            return "/uploads/" + uniqueFileName;
//        }
//    }
//}

using AppSecAssignmentTest1.Services;
using AppSecAssignmentTest1.ViewModels;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Security.Claims;
using System.Text.Encodings.Web;
using System.Text.RegularExpressions;
using System.Linq;

namespace AppSecAssignmentTest1.Pages
{
    [ValidateAntiForgeryToken] // CSRF Protection
    public class RegisterModel : PageModel
    {
        private readonly IWebHostEnvironment _env;
        private readonly UserManager<IdentityUser> userManager;
        private readonly SignInManager<IdentityUser> signInManager;
        private readonly AuditLogService _auditLogService;
        private readonly GoogleReCaptchaService _recaptchaService;
        private readonly PasswordHistoryService _passwordHistoryService;

        [BindProperty]
        public Register RModel { get; set; }

        [BindProperty]
        public string RecaptchaToken { get; set; }

        public RegisterModel(
            UserManager<IdentityUser> userManager,
            SignInManager<IdentityUser> signInManager,
            IWebHostEnvironment env,
            AuditLogService auditLogService,
            GoogleReCaptchaService recaptchaService,
            PasswordHistoryService passwordHistoryService)
        {
            this.userManager = userManager;
            this.signInManager = signInManager;
            _env = env;
            _auditLogService = auditLogService;
            _recaptchaService = recaptchaService;
            _passwordHistoryService = passwordHistoryService;
        }

        public void OnGet() { }

        public async Task<IActionResult> OnPostAsync()
        {
            // 1. Verify reCAPTCHA (Bot Protection)
            var recaptchaResult = await _recaptchaService.VerifyTokenAsync(RecaptchaToken, "register", 0.5);
            if (!recaptchaResult.Success)
            {
                ModelState.AddModelError("", "reCAPTCHA verification failed. Please try again.");
                await _auditLogService.LogRegistrationAsync(RModel?.Email ?? "Unknown", false);
                return Page();
            }

            if (!ModelState.IsValid)
                return Page();

            // 2. SERVER-SIDE INPUT VALIDATION AND SANITIZATION

            // Photo validation (JPG only, 2MB max)
            if (RModel.Photo != null)
            {
                // Check file size (2 MB)
                if (RModel.Photo.Length > 2 * 1024 * 1024)
                {
                    ModelState.AddModelError("RModel.Photo", "Photo must be 2 MB or smaller.");
                    return Page();
                }

                // Validate file extension
                var extension = Path.GetExtension(RModel.Photo.FileName).ToLowerInvariant();
                if (extension != ".jpg" && extension != ".jpeg")
                {
                    ModelState.AddModelError("RModel.Photo", "Only JPG files are allowed.");
                    return Page();
                }

                // Verify actual file content (magic numbers) - Security best practice
                using (var stream = RModel.Photo.OpenReadStream())
                {
                    var header = new byte[2];
                    stream.Read(header, 0, 2);
                    if (header[0] != 0xFF || header[1] != 0xD8)
                    {
                        ModelState.AddModelError("RModel.Photo", "File is not a valid JPG image.");
                        return Page();
                    }
                }
            }

            // 3. SANITIZE AND VALIDATE ALL INPUTS (XSS & Injection Prevention)

            var encoder = HtmlEncoder.Default;

            // First Name - letters and spaces only
            var firstName = ValidateAndSanitizeName(RModel.FirstName, "First Name");
            if (firstName == null)
            {
                ModelState.AddModelError("RModel.FirstName", "First name can only contain letters and spaces.");
                return Page();
            }

            // Last Name - letters and spaces only  
            var lastName = ValidateAndSanitizeName(RModel.LastName, "Last Name");
            if (lastName == null)
            {
                ModelState.AddModelError("RModel.LastName", "Last name can only contain letters and spaces.");
                return Page();
            }

            // Email - validate format and sanitize
            var email = ValidateAndSanitizeEmail(RModel.Email);
            if (email == null)
            {
                ModelState.AddModelError("RModel.Email", "Invalid email format.");
                return Page();
            }

            // Mobile Number - digits only
            var mobile = ValidateAndSanitizePhone(RModel.MobileNo);
            if (mobile == null)
            {
                ModelState.AddModelError("RModel.MobileNo", "Mobile number must be 8-15 digits.");
                return Page();
            }

            // Credit Card - digits only, validate length
            var ccDigits = ValidateAndSanitizeCreditCard(RModel.CreditCardNo);
            if (ccDigits == null)
            {
                ModelState.AddModelError("RModel.CreditCardNo", "Invalid credit card number (must be 13-19 digits).");
                return Page();
            }

            // Addresses - sanitize but allow special characters (as per requirement)
            var billing = SanitizeText(RModel.BillingAddress, 200);
            var shipping = SanitizeText(RModel.ShippingAddress, 200);

            if (string.IsNullOrWhiteSpace(billing))
            {
                ModelState.AddModelError("RModel.BillingAddress", "Billing address is required.");
                return Page();
            }

            if (string.IsNullOrWhiteSpace(shipping))
            {
                ModelState.AddModelError("RModel.ShippingAddress", "Shipping address is required.");
                return Page();
            }

            // 4. CHECK FOR DUPLICATE EMAIL
            var existingUser = await userManager.FindByEmailAsync(email);
            if (existingUser != null)
            {
                ModelState.AddModelError("RModel.Email", "Email is already registered.");
                await _auditLogService.LogRegistrationAsync(email, false);
                return Page();
            }

            // 5. ENCRYPT CREDIT CARD (Protection of sensitive data)
            string encryptedCreditCard = EncryptionService.Encrypt(ccDigits);

            // 6. CREATE USER ACCOUNT
            var user = new IdentityUser
            {
                UserName = email,
                Email = email
            };

            var createResult = await userManager.CreateAsync(user, RModel.Password);
            if (!createResult.Succeeded)
            {
                foreach (var error in createResult.Errors)
                    ModelState.AddModelError("", error.Description);

                await _auditLogService.LogRegistrationAsync(email, false);
                return Page();
            }

            // 7. SAVE PASSWORD HISTORY (for password rotation requirement)
            await _passwordHistoryService.AddPasswordToHistoryAsync(user);

            // 8. SAVE PHOTO
            var photoPath = SavePhoto(RModel.Photo);

            // 9. STORE USER DATA AS CLAIMS (Already HTML-encoded for defense-in-depth)
            await userManager.AddClaimAsync(user, new Claim("FirstName", encoder.Encode(firstName)));
            await userManager.AddClaimAsync(user, new Claim("LastName", encoder.Encode(lastName)));
            await userManager.AddClaimAsync(user, new Claim("CreditCardNo", encryptedCreditCard)); // Already encrypted
            await userManager.AddClaimAsync(user, new Claim("MobileNo", encoder.Encode(mobile)));
            await userManager.AddClaimAsync(user, new Claim("BillingAddress", encoder.Encode(billing)));
            await userManager.AddClaimAsync(user, new Claim("ShippingAddress", encoder.Encode(shipping)));
            await userManager.AddClaimAsync(user, new Claim("PhotoPath", encoder.Encode(photoPath ?? "")));

            // 10. LOG SUCCESSFUL REGISTRATION
            await _auditLogService.LogRegistrationAsync(email, true);

            // 11. REDIRECT TO LOGIN PAGE (User must login manually)
            TempData["SuccessMessage"] = "Registration successful! Please login with your credentials.";
            return RedirectToPage("Login");
        }

        // ===== SECURITY VALIDATION HELPER METHODS =====

        /// <summary>
        /// Validates and sanitizes name fields (letters and spaces only)
        /// </summary>
        private string ValidateAndSanitizeName(string name, string fieldName)
        {
            if (string.IsNullOrWhiteSpace(name))
                return null;

            name = name.Trim();

            // Check for dangerous patterns (XSS/Injection)
            if (ContainsDangerousPatterns(name))
                return null;

            // Only allow letters and spaces
            if (!Regex.IsMatch(name, @"^[A-Za-z\s]{1,50}$"))
                return null;

            // Limit length
            if (name.Length > 50)
                name = name.Substring(0, 50);

            return name;
        }

        /// <summary>
        /// Validates and sanitizes email address
        /// </summary>
        private string ValidateAndSanitizeEmail(string email)
        {
            if (string.IsNullOrWhiteSpace(email))
                return null;

            email = email.Trim().ToLowerInvariant();

            // Remove dangerous characters
            email = Regex.Replace(email, "<.*?>", string.Empty);

            // Validate email format
            var emailPattern = @"^[a-zA-Z0-9._%+-]+@[a-zA-Z0-9.-]+\.[a-zA-Z]{2,}$";
            if (!Regex.IsMatch(email, emailPattern))
                return null;

            // Prevent SQL injection attempts in email
            var sqlPatterns = new[] { "'", "\"", ";", "--", "/*", "*/", "exec", "execute", "select", "insert", "update", "delete", "drop" };
            foreach (var pattern in sqlPatterns)
            {
                if (email.Contains(pattern, StringComparison.OrdinalIgnoreCase))
                    return null;
            }

            // Limit length
            if (email.Length > 100)
                return null;

            return email;
        }

        /// <summary>
        /// Validates and sanitizes phone number (digits only)
        /// </summary>
        private string ValidateAndSanitizePhone(string phone)
        {
            if (string.IsNullOrWhiteSpace(phone))
                return null;

            // Extract only digits
            var digits = new string(phone.Where(char.IsDigit).ToArray());

            // Validate length (8-15 digits)
            if (digits.Length < 8 || digits.Length > 15)
                return null;

            return digits;
        }

        /// <summary>
        /// Validates and sanitizes credit card number
        /// </summary>
        private string ValidateAndSanitizeCreditCard(string creditCard)
        {
            if (string.IsNullOrWhiteSpace(creditCard))
                return null;

            // Extract only digits
            var digits = new string(creditCard.Where(char.IsDigit).ToArray());

            // Validate length (13-19 digits for most credit cards)
            if (digits.Length < 13 || digits.Length > 19)
                return null;

            return digits;
        }

        /// <summary>
        /// Sanitizes general text input (allows special chars but removes dangerous patterns)
        /// </summary>
        private string SanitizeText(string text, int maxLength)
        {
            if (string.IsNullOrWhiteSpace(text))
                return string.Empty;

            text = text.Trim();

            // Remove script tags and dangerous HTML
            text = Regex.Replace(text, "<script.*?</script>", string.Empty, RegexOptions.IgnoreCase);
            text = Regex.Replace(text, "javascript:", string.Empty, RegexOptions.IgnoreCase);
            text = Regex.Replace(text, "onerror", string.Empty, RegexOptions.IgnoreCase);
            text = Regex.Replace(text, "onload", string.Empty, RegexOptions.IgnoreCase);

            // Remove SQL injection keywords
            var sqlKeywords = new[] { "exec ", "execute ", "sp_", "xp_", "drop table", "drop database" };
            foreach (var keyword in sqlKeywords)
            {
                text = Regex.Replace(text, keyword, string.Empty, RegexOptions.IgnoreCase);
            }

            // Limit length
            if (text.Length > maxLength)
                text = text.Substring(0, maxLength);

            return text;
        }

        /// <summary>
        /// Checks if input contains dangerous patterns (XSS/Injection)
        /// </summary>
        private bool ContainsDangerousPatterns(string input)
        {
            if (string.IsNullOrWhiteSpace(input))
                return false;

            var dangerousPatterns = new[]
            {
                "<script", "javascript:", "onerror", "onload", "eval(",
                "<iframe", "src=", "href=", "onclick", "<?php"
            };

            return dangerousPatterns.Any(pattern =>
                input.Contains(pattern, StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>
        /// Saves uploaded photo securely
        /// </summary>
        private string SavePhoto(IFormFile photo)
        {
            if (photo == null || photo.Length == 0)
                return null;

            var uploadsFolder = Path.Combine(_env.WebRootPath, "uploads");
            if (!Directory.Exists(uploadsFolder))
                Directory.CreateDirectory(uploadsFolder);

            // Generate unique filename (prevents directory traversal attacks)
            var uniqueFileName = Guid.NewGuid() + ".jpg"; // Force .jpg extension
            var filePath = Path.Combine(uploadsFolder, uniqueFileName);

            using (var stream = new FileStream(filePath, FileMode.Create))
            {
                photo.CopyTo(stream);
            }

            return "/uploads/" + uniqueFileName;
        }
    }
}