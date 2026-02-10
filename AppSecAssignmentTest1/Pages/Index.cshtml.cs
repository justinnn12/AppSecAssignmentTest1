
using AppSecAssignmentTest1.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Security.Claims;

namespace AppSecAssignmentTest1.Pages
{
    [Authorize] // Require authentication
    public class IndexModel : PageModel
    {
        private readonly UserManager<IdentityUser> _userManager;
        private readonly AuditLogService _auditLogService;

        // Properties to display on the page
        public string FirstName { get; set; }
        public string LastName { get; set; }
        public string Email { get; set; }
        public string CreditCardNo { get; set; } // Will display decrypted
        public string CreditCardNoMasked { get; set; } // Masked version
        public string MobileNo { get; set; }
        public string BillingAddress { get; set; }
        public string ShippingAddress { get; set; }
        public string PhotoPath { get; set; }

        // Debug property
        public string DebugMessage { get; set; }

        public IndexModel(UserManager<IdentityUser> userManager, AuditLogService auditLogService)
        {
            _userManager = userManager;
            _auditLogService = auditLogService;
        }

        public async Task<IActionResult> OnGetAsync()
        {
            try
            {
                // Get current user
                var currentUser = await _userManager.GetUserAsync(User);
                if (currentUser == null)
                {
                    DebugMessage = "User not found - redirecting to login";
                    return RedirectToPage("/Login");
                }

                // Set email
                Email = currentUser.Email;

                // Get user claims
                var claims = await _userManager.GetClaimsAsync(currentUser);

                // Load data from claims
                FirstName = claims.FirstOrDefault(c => c.Type == "FirstName")?.Value ?? "";
                LastName = claims.FirstOrDefault(c => c.Type == "LastName")?.Value ?? "";
                var encryptedCreditCard = claims.FirstOrDefault(c => c.Type == "CreditCardNo")?.Value ?? "";
                MobileNo = claims.FirstOrDefault(c => c.Type == "MobileNo")?.Value ?? "";
                BillingAddress = claims.FirstOrDefault(c => c.Type == "BillingAddress")?.Value ?? "";
                ShippingAddress = claims.FirstOrDefault(c => c.Type == "ShippingAddress")?.Value ?? "";
                PhotoPath = claims.FirstOrDefault(c => c.Type == "PhotoPath")?.Value ?? "";

                // Decrypt credit card if it exists
                if (!string.IsNullOrEmpty(encryptedCreditCard))
                {
                    try
                    {
                        CreditCardNo = EncryptionService.Decrypt(encryptedCreditCard);

                        // Create masked version (show last 4 digits only)
                        if (!string.IsNullOrEmpty(CreditCardNo) && CreditCardNo.Length >= 4)
                        {
                            CreditCardNoMasked = "**** **** **** " + CreditCardNo.Substring(CreditCardNo.Length - 4);
                        }
                        else
                        {
                            CreditCardNoMasked = "****";
                        }
                    }
                    catch (Exception ex)
                    {
                        DebugMessage = $"Decryption error: {ex.Message}";
                        CreditCardNo = "Error decrypting";
                        CreditCardNoMasked = "****";
                    }
                }
                else
                {
                    CreditCardNo = "Not provided";
                    CreditCardNoMasked = "****";
                }

                // Check session (optional - for multiple login detection)
                var sessionId = HttpContext.Session.GetString("SessionId");
                var sessionEmail = HttpContext.Session.GetString("UserEmail");

                if (string.IsNullOrEmpty(sessionId) || string.IsNullOrEmpty(sessionEmail))
                {
                    // Session expired or doesn't exist - create new one
                    var newSessionId = Guid.NewGuid().ToString();
                    HttpContext.Session.SetString("SessionId", newSessionId);
                    HttpContext.Session.SetString("UserEmail", currentUser.Email);

                    // Update session claim
                    var oldSessionClaim = claims.FirstOrDefault(c => c.Type == "SessionId");
                    if (oldSessionClaim != null)
                    {
                        await _userManager.RemoveClaimAsync(currentUser, oldSessionClaim);
                    }
                    await _userManager.AddClaimAsync(currentUser, new Claim("SessionId", newSessionId));
                }
                else
                {
                    // Validate session matches stored session
                    var storedSessionId = claims.FirstOrDefault(c => c.Type == "SessionId")?.Value;

                    if (!string.IsNullOrEmpty(storedSessionId) && storedSessionId != sessionId)
                    {
                        // Another login detected - current session is invalid
                        await _auditLogService.LogActivityAsync(
                            sessionEmail,
                            "Session Invalidated",
                            true,
                            "Another login detected from different location");

                        HttpContext.Session.Clear();
                        TempData["Message"] = "You have been logged out because you logged in from another location.";
                        return RedirectToPage("/Login");
                    }
                }

                // Debug info
                DebugMessage = $"User: {Email}, Claims found: {claims.Count()}";

                return Page();
            }
            catch (Exception ex)
            {
                DebugMessage = $"Error: {ex.Message}";
                return Page();
            }
        }
    }
}